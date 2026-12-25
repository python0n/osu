// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using osu.Framework.Allocation;
using osu.Framework.Bindables;
using osu.Framework.Graphics;
using osu.Framework.Logging;
using osu.Game.Beatmaps;
using osu.Game.IO;
using osu.Game.Online.API;
using osu.Game.Online.API.Requests;
using osu.Game.Online.API.Requests.Responses;
using osu.Game.Rulesets;

namespace osu.Game.Training
{
    /// <summary>
    /// Counts the replays osu!(stable) keeps on this computer for the training center and sends the numbers to TSG.
    /// Files are only read, and the replays themselves stay here.
    /// </summary>
    public partial class TrainingImporter : Component
    {
        private const int plays_at_once = 100;

        public IBindable<ImportState> State => state;

        /// <summary>From 0 to 1, while replays are looked for or counted.</summary>
        public IBindable<double> Progress => progress;

        private readonly Bindable<ImportState> state = new Bindable<ImportState>();
        private readonly BindableDouble progress = new BindableDouble();

        /// <summary>Names found in the replays with the number of usable plays, the most frequent first.</summary>
        public IReadOnlyList<(string Name, int Plays)> Players { get; private set; } = Array.Empty<(string, int)>();

        public ImportResult Result { get; private set; }

        [Resolved]
        private IAPIProvider api { get; set; } = null!;

        [Resolved]
        private BeatmapManager beatmaps { get; set; } = null!;

        [Resolved]
        private RulesetStore rulesets { get; set; } = null!;

        private CancellationTokenSource cancellation = new CancellationTokenSource();
        private List<StableReplay> replays = new List<StableReplay>();

        /// <summary>Reads who played what. Ends in <see cref="ImportState.Found"/>.</summary>
        public void Look(StableStorage storage)
        {
            var token = restart(ImportState.Looking);
            string[] folders = { storage.GetFullPath(Path.Combine(@"Data", @"r")), storage.GetFullPath(@"Replays") };

            run(token, () =>
            {
                string[] files = folders.Where(Directory.Exists).SelectMany(f => Directory.EnumerateFiles(f, @"*.osr")).ToArray();
                var found = new Dictionary<string, StableReplay>();

                for (int i = 0; i < files.Length; i++)
                {
                    token.ThrowIfCancellationRequested();

                    // the same play can be in both folders
                    if (StableReplay.ReadHeader(files[i]) is StableReplay replay && replay.Usable)
                        found[replay.Hash] = replay;

                    if (i % 50 == 0) report(token, (double)i / files.Length);
                }

                var players = found.Values.GroupBy(r => r.Player).Select(g => (g.Key, g.Count())).OrderByDescending(p => p.Item2).ToList();

                finish(token, ImportState.Found, () =>
                {
                    replays = found.Values.ToList();
                    Players = players;
                });

                return Task.CompletedTask;
            });
        }

        /// <summary>Counts and sends the plays of the given names. What the server has already is left out.</summary>
        public void Import(StableStorage storage, IReadOnlyCollection<string> names)
        {
            var token = restart(ImportState.Counting);
            var chosen = replays.Where(r => names.Contains(r.Player)).ToList();
            string database = storage.GetFullPath(@"osu!.db"), songs = storage.GetSongStorage().GetFullPath(string.Empty);

            run(token, async () =>
            {
                var known = (await perform(new GetTrainingPlaysRequest()).ConfigureAwait(false)).Replays;
                var todo = chosen.Where(r => !known.Contains(r.Hash[..16])).GroupBy(r => r.BeatmapHash).ToList();
                int amount = todo.Sum(g => g.Count()), done = 0, saved = 0, onServer = 0, noBeatmap = 0, unusable = 0;

                if (amount > 0)
                {
                    var files = StableBeatmaps.Load(database, songs, token);
                    var measurer = rulesets.GetRuleset(0)?.CreateInstance().CreateTrainingMeasurer() ?? throw new InvalidOperationException(@"osu! ruleset is missing");

                    // also stops the threads when sending fails
                    using (var stopping = CancellationTokenSource.CreateLinkedTokenSource(token))
                    {
                        var stop = stopping.Token;
                        // not disposed: a thread can still be adding to it
                        var counted = new BlockingCollection<APITrainingPlay>();
                        var queue = new ConcurrentQueue<IGrouping<string, StableReplay>>(todo);
                        // leaves most of the processor to the game
                        int threads = Math.Clamp(Environment.ProcessorCount / 3, 1, 4), working = threads;

                        for (int i = 0; i < threads; i++)
                        {
                            var thread = new Thread(() =>
                            {
                                try
                                {
                                    while (!stop.IsCancellationRequested && queue.TryDequeue(out var plays))
                                    {
                                        IWorkingBeatmap? beatmap = findBeatmap(files, plays.Key);
                                        if (beatmap == null) Interlocked.Add(ref noBeatmap, plays.Count());

                                        foreach (var replay in plays)
                                        {
                                            if (stop.IsCancellationRequested) break;

                                            if (beatmap != null) counted.Add(count(measurer, beatmap, replay));
                                            report(token, (double)Interlocked.Increment(ref done) / amount);
                                        }
                                    }
                                }
                                finally
                                {
                                    if (Interlocked.Decrement(ref working) == 0) counted.CompleteAdding();
                                }
                            })
                            {
                                IsBackground = true,
                                Priority = ThreadPriority.Lowest,
                                Name = @"training import",
                            };
                            thread.Start();
                        }

                        var batch = new List<APITrainingPlay>();

                        try
                        {
                            foreach (var play in counted.GetConsumingEnumerable())
                            {
                                if (play.Data == null) unusable++;
                                batch.Add(play);
                                if (batch.Count == plays_at_once) await send().ConfigureAwait(false);
                            }

                            await send().ConfigureAwait(false);
                        }
                        finally
                        {
                            stopping.Cancel();
                        }

                        async Task send()
                        {
                            token.ThrowIfCancellationRequested();
                            if (batch.Count == 0) return;

                            var answer = await perform(new PostTrainingPlaysRequest(batch.ToArray())).ConfigureAwait(false);
                            saved += answer.Saved;
                            onServer += answer.OnServer;
                            batch.Clear();
                        }
                    }
                }

                finish(token, ImportState.Done, () => Result = new ImportResult(saved, chosen.Count - amount, onServer, noBeatmap, unusable));
            });
        }

        private static APITrainingPlay count(ITrainingMeasurer measurer, IWorkingBeatmap beatmap, StableReplay replay)
        {
            string? data = null;

            try
            {
                data = measurer.Measure(beatmap, replay, replay.ReadFrames());
            }
            catch (Exception e)
            {
                // broken files and beatmaps made to be impossible to load
                Logger.Log($"Replay {replay.Hash} was not counted: {e.GetType().Name} {e.Message}");
            }

            return new APITrainingPlay
            {
                Replay = replay.Hash,
                BeatmapHash = replay.BeatmapHash,
                PlayedAt = replay.Date.ToUnixTimeSeconds(),
                Score = replay.TotalScore,
                MaxCombo = replay.MaxCombo,
                Misses = replay.Misses,
                Data = data,
            };
        }

        private IWorkingBeatmap? findBeatmap(StableBeatmaps files, string hash)
        {
            try
            {
                if (files.Find(hash) is string path)
                    return new FlatWorkingBeatmap(path);

                if (beatmaps.QueryBeatmap(b => b.MD5Hash == hash) is BeatmapInfo info)
                {
                    var working = beatmaps.GetWorkingBeatmap(info);
                    // loaded here, so that a file which can not be read is not tried for every play
                    return working.Beatmap.HitObjects.Count > 0 ? working : null;
                }
            }
            catch (Exception e)
            {
                Logger.Log($"Beatmap {hash} could not be read: {e.GetType().Name} {e.Message}");
            }

            return null;
        }

        private async Task<T> perform<T>(APIRequest<T> request) where T : class
        {
            await api.PerformAsync(request).ConfigureAwait(false);
            return request.CompletionState == APIRequestCompletionState.Completed && request.Response != null ? request.Response : throw new IOException(@"TSG did not answer");
        }

        /// <summary>Stops the work. Plays sent so far stay on the server.</summary>
        public void Cancel()
        {
            cancellation.Cancel();
            state.Value = ImportState.Idle;
        }

        private CancellationToken restart(ImportState next)
        {
            cancellation.Cancel();
            cancellation = new CancellationTokenSource();
            progress.Value = 0;
            state.Value = next;
            return cancellation.Token;
        }

        private void run(CancellationToken token, Func<Task> work) => Task.Run(async () =>
        {
            try
            {
                await work().ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
            }
            catch (Exception e)
            {
                Logger.Error(e, @"Counting replays for the training center failed");
                finish(token, ImportState.Failed);
            }
        }, token);

        private void report(CancellationToken token, double value) => Schedule(() =>
        {
            if (!token.IsCancellationRequested && value > progress.Value) progress.Value = value;
        });

        private void finish(CancellationToken token, ImportState next, Action? before = null) => Schedule(() =>
        {
            if (token.IsCancellationRequested) return;

            before?.Invoke();
            state.Value = next;
        });

        protected override void Dispose(bool isDisposing)
        {
            cancellation.Cancel();
            base.Dispose(isDisposing);
        }

        public enum ImportState
        {
            Idle,
            Looking,
            Found,
            Counting,
            Done,
            Failed,
        }

        /// <param name="Saved">new plays which are now in the numbers</param>
        /// <param name="Before">sent earlier</param>
        /// <param name="OnServer">played on TSG, so they were there already</param>
        /// <param name="NoBeatmap">the beatmap is not on this computer</param>
        /// <param name="Unusable">too short, or the replay does not agree with its result</param>
        public readonly record struct ImportResult(int Saved, int Before, int OnServer, int NoBeatmap, int Unusable);
    }
}
