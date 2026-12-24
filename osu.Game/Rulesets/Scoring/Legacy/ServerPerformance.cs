// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Win32.SafeHandles;
using osu.Framework.Extensions;
using osu.Framework.Logging;
using osu.Game.Beatmaps;
using osu.Game.Beatmaps.Legacy;
using osu.Game.Extensions;
using osu.Game.Rulesets.Difficulty;
using osu.Game.Rulesets.Mods;
using osu.Game.Scoring;
using osu.Game.Scoring.Legacy;

namespace osu.Game.Rulesets.Scoring.Legacy
{
    /// <summary>
    /// TSG: pp of a play counted by the same library as on the server (see tsg-pp in this repository).
    /// The calculators of lazer are newer, so their numbers are different from those in the rankings.
    /// </summary>
    public class ServerPerformance : IDisposable
    {
        private const string library = "tsg_pp";

        private readonly int rulesetId;
        private readonly Task<Handle?> opening;

        private ServerPerformance(int rulesetId, Task<Handle?> opening)
        {
            this.rulesetId = rulesetId;
            this.opening = opening;
        }

        /// <param name="ruleset">The ruleset being played.</param>
        /// <param name="mods">Mods of the play, only those which <see cref="StableScoreCounter.Supports"/> accepts.</param>
        /// <param name="readMap">Reads the .osu file. Called on another thread.</param>
        public static ServerPerformance Create(Ruleset ruleset, IReadOnlyList<Mod> mods, Func<byte[]?> readMap)
        {
            int id = ruleset.RulesetInfo.OnlineID;
            // the server does not count cheats at all
            var counted = mods.WithoutUncountedCheats().ToArray();

            var legacyMods = ruleset.ConvertToLegacyMods(counted);
            // Daycore is Half Time with another sound
            if (counted.OfType<ModDaycore>().Any())
                legacyMods |= LegacyMods.HalfTime;

            double speed = counted.OfType<ModRateAdjust>().FirstOrDefault(m => !m.SpeedChange.IsDefault)?.SpeedChange.Value ?? 0;

            return new ServerPerformance(id, Task.Run(() =>
            {
                try
                {
                    byte[]? map = readMap();
                    if (map == null)
                        return null;

                    var handle = tsg_pp_open(map, (nuint)map.Length, (byte)id, (uint)legacyMods, speed);
                    if (!handle.IsInvalid)
                        return handle;

                    handle.Dispose();
                    Logger.Log("pp of this map can't be counted like on the server", LoggingTarget.Runtime, LogLevel.Important);
                }
                catch (Exception e)
                {
                    // there is no library for this system: the counter shows pp of lazer
                    Logger.Log($"pp can't be counted like on the server: {e.Message}");
                }

                return null;
            }));
        }

        /// <summary>
        /// The same for a map from the local database.
        /// </summary>
        public static ServerPerformance Create(Ruleset ruleset, IReadOnlyList<Mod> mods, WorkingBeatmap working)
        {
            string? path = working.BeatmapInfo.File?.File.GetStoragePath();

            return Create(ruleset, mods, () =>
            {
                if (path == null)
                    return null;

                using (var stream = working.GetStream(path))
                    return stream?.ReadAllBytesToArray();
            });
        }

        /// <summary>
        /// Pp of a finished play which came without them from the server, for example one from the local database.
        /// Null when it can't be counted like on the server. Takes a while, not for the update thread.
        /// </summary>
        /// <param name="beatmaps">Where the map of the play is.</param>
        /// <param name="score">The play.</param>
        public static double? CountFinished(BeatmapManager? beatmaps, ScoreInfo score) => countFinished(beatmaps, score, false)?.Achieved.Total;

        /// <summary>
        /// What the pp of a finished play are made of, next to the same play without any mistake.
        /// </summary>
        public static (Parts Achieved, Parts Maximum)? CountBreakdown(BeatmapManager? beatmaps, ScoreInfo score) => countFinished(beatmaps, score, true);

        private static (Parts Achieved, Parts Maximum)? countFinished(BeatmapManager? beatmaps, ScoreInfo score, bool withMaximum)
        {
            if (beatmaps == null || score.BeatmapInfo == null || !StableScoreCounter.Supports(score.Mods) || (withMaximum && score.MaximumStatistics.Count == 0))
                return null;

            var working = beatmaps.GetWorkingBeatmap(score.BeatmapInfo);
            int objects = working.BeatmapInfo.TotalObjectCount;
            int ruleset = score.Ruleset.OnlineID;

            using (var performance = Create(score.Ruleset.CreateInstance(), score.Mods, working))
            {
                if (performance.CountParts(HitsOf(score, ruleset, objects)) is not Parts achieved)
                    return null;

                if (!withMaximum)
                    return (achieved, default);

                if (performance.CountParts(HitsOf(PerfectPlay(score), ruleset, objects)) is not Parts maximum)
                    return null;

                return (achieved, maximum);
            }
        }

        /// <summary>The same play without any mistake.</summary>
        public static ScoreInfo PerfectPlay(ScoreInfo score) => new ScoreInfo(score.BeatmapInfo, score.Ruleset)
        {
            Mods = score.Mods,
            Statistics = score.MaximumStatistics,
            MaximumStatistics = score.MaximumStatistics,
            MaxCombo = score.GetMaximumAchievableCombo(),
        };

        /// <summary>
        /// Pp of the play so far, null when it can't be counted here. Waits until the map is read.
        /// </summary>
        /// <param name="score">Combo, statistics and maximum statistics of the play.</param>
        /// <param name="objects">How many objects the map has.</param>
        public double? Count(ScoreInfo score, int objects) => Count(HitsOf(score, rulesetId, objects));

        public double? Count(Hits hits)
        {
            var handle = opening.GetAwaiter().GetResult();

            if (handle == null || hits.Judged == 0)
                return handle == null ? null : 0;

            try
            {
                double pp = tsg_pp_count(handle, hits);
                return pp < 0 ? null : pp;
            }
            catch (ObjectDisposedException)
            {
                return null;
            }
        }

        /// <summary>The same as <see cref="Count(Hits)"/>, with what the pp are made of.</summary>
        public Parts? CountParts(Hits hits)
        {
            var handle = opening.GetAwaiter().GetResult();

            if (handle == null)
                return null;
            if (hits.Judged == 0)
                return default(Parts);

            try
            {
                return tsg_pp_parts(handle, hits, out var parts) != 0 ? parts : null;
            }
            catch (ObjectDisposedException)
            {
                return null;
            }
        }

        public static Hits HitsOf(ScoreInfo score, int rulesetId, int objects)
        {
            var hits = new Hits
            {
                Combo = (uint)score.MaxCombo,
                Geki = (uint)(score.GetCountGeki() ?? 0),
                Great = (uint)(score.GetCount300() ?? 0),
                Katu = (uint)(score.GetCountKatu() ?? 0),
                Ok = (uint)(score.GetCount100() ?? 0),
                Meh = (uint)(score.GetCount50() ?? 0),
                Miss = (uint)(score.GetCountMiss() ?? 0),
            };

            int judged = judgedOf(score.Statistics);
            int all = judgedOf(score.MaximumStatistics);

            // the whole map is counted without this, exactly as the server does it
            if (judged < all)
            {
                hits.Passed = rulesetId == 3
                    // a hold note is one object with two judgements
                    ? (uint)Math.Clamp((long)Math.Round((double)judged / all * objects), 1, Math.Max(1, objects))
                    : (uint)Math.Max(1, judged);
            }

            return hits;

            int judgedOf(IReadOnlyDictionary<HitResult, int> statistics) => statistics.Sum(s =>
                s.Key.IsBasic() || (rulesetId == 2 && s.Key is HitResult.LargeTickHit or HitResult.LargeTickMiss) ? s.Value : 0);
        }

        public void Dispose()
        {
            opening.ContinueWith(t => t.GetResultSafely()?.Dispose(), TaskContinuationOptions.OnlyOnRanToCompletion);
            GC.SuppressFinalize(this);
        }

        /// <summary>A play counted like in stable. The same layout as in tsg-pp.</summary>
        [StructLayout(LayoutKind.Sequential)]
        public struct Hits
        {
            public uint Combo;
            public uint Geki;
            public uint Great;
            public uint Katu;
            public uint Ok;
            public uint Meh;
            public uint Miss;

            /// <summary>Objects played so far, 0 when it was the whole map.</summary>
            public uint Passed;

            public readonly uint Judged => Geki + Great + Katu + Ok + Meh + Miss;
        }

        /// <summary>What the pp of a play are made of, 0 for what a mode does not have. The same layout as in tsg-pp.</summary>
        [StructLayout(LayoutKind.Sequential)]
        public struct Parts
        {
            public double Total;
            public double Aim;
            public double Speed;
            public double Accuracy;
            public double Flashlight;
            public double Difficulty;

            /// <summary>For the breakdown of pp on the results screen, with the names used by the calculators of lazer.</summary>
            public readonly IEnumerable<PerformanceDisplayAttribute> GetAttributesForDisplay()
            {
                yield return new PerformanceDisplayAttribute(nameof(Total), "Achieved PP", Total);
                yield return new PerformanceDisplayAttribute(nameof(Aim), "Aim", Aim);
                yield return new PerformanceDisplayAttribute(nameof(Speed), "Speed", Speed);
                yield return new PerformanceDisplayAttribute(nameof(Difficulty), "Difficulty", Difficulty);
                yield return new PerformanceDisplayAttribute(nameof(Accuracy), "Accuracy", Accuracy);
                yield return new PerformanceDisplayAttribute(nameof(Flashlight), "Flashlight Bonus", Flashlight);
            }
        }

        private class Handle : SafeHandleZeroOrMinusOneIsInvalid
        {
            public Handle()
                : base(true)
            {
            }

            protected override bool ReleaseHandle()
            {
                tsg_pp_close(handle);
                return true;
            }
        }

        [DllImport(library, CallingConvention = CallingConvention.Cdecl)]
        private static extern Handle tsg_pp_open(byte[] osu, nuint length, byte mode, uint mods, double clockRate);

        [DllImport(library, CallingConvention = CallingConvention.Cdecl)]
        private static extern double tsg_pp_count(Handle play, Hits hits);

        [DllImport(library, CallingConvention = CallingConvention.Cdecl)]
        private static extern byte tsg_pp_parts(Handle play, Hits hits, out Parts parts);

        [DllImport(library, CallingConvention = CallingConvention.Cdecl)]
        private static extern void tsg_pp_close(IntPtr play);

        /// <summary>
        /// Counts one play at a time on another thread. When plays come faster, only the last one is counted.
        /// </summary>
        public class Live
        {
            private readonly ServerPerformance performance;
            private readonly Action<double?> counted;
            private readonly Lock mutex = new Lock();

            private Hits? next;
            private bool running;

            /// <param name="performance">What counts.</param>
            /// <param name="counted">Called on another thread.</param>
            public Live(ServerPerformance performance, Action<double?> counted)
            {
                this.performance = performance;
                this.counted = counted;
            }

            public void Request(Hits hits)
            {
                lock (mutex)
                {
                    next = hits;
                    if (running)
                        return;

                    running = true;
                }

                Task.Run(run);
            }

            private void run()
            {
                while (true)
                {
                    Hits hits;

                    lock (mutex)
                    {
                        if (next == null)
                        {
                            running = false;
                            return;
                        }

                        hits = next.Value;
                        next = null;
                    }

                    double? pp = null;

                    try
                    {
                        pp = performance.Count(hits);
                    }
                    catch (Exception e)
                    {
                        Logger.Log($"pp not counted: {e.Message}");
                    }

                    counted(pp);
                }
            }
        }
    }
}
