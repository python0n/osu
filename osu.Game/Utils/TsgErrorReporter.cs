// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json;
using osu.Framework;
using osu.Framework.Allocation;
using osu.Framework.Bindables;
using osu.Framework.Development;
using osu.Framework.Logging;
using osu.Framework.Platform;
using osu.Game.Beatmaps;
using osu.Game.Online.API;
using osu.Game.Online.API.Requests;
using osu.Game.Rulesets.Mods;

namespace osu.Game.Utils
{
    /// <summary>
    /// Sends errors of the game to TSG, where they are reviewed on the website.
    /// </summary>
    /// <remarks>
    /// Every report is a file until the server confirms it, so one from a crash or from before logging in goes out the next time.
    /// </remarks>
    public class TsgErrorReporter : IDisposable
    {
        private const int max_per_session = 20;
        private const int max_waiting = 20;
        private const int max_log_lines = 40;

        private readonly OsuGame game;
        private readonly Storage storage;
        private readonly Queue<string> recentLog = new Queue<string>();
        private readonly HashSet<string> alreadySent = new HashSet<string>();
        private readonly object sync = new object();

        private IAPIProvider? api;
        private IBindable<APIState>? apiState;
        private bool sending;
        private int count;

        public TsgErrorReporter(OsuGame game, Storage cacheStorage)
        {
            this.game = game;
            storage = cacheStorage.GetStorageForDirectory(@"tsg-errors");

            if (DebugUtils.IsNUnitRunning)
                return;

            Logger.NewEntry += onLogEntry;
        }

        public void AttachApi(IAPIProvider provider)
        {
            if (DebugUtils.IsNUnitRunning)
                return;

            api = provider;
            apiState = provider.State.GetBoundCopy();
            apiState.BindValueChanged(s =>
            {
                if (s.NewValue == APIState.Online)
                    sendWaiting();
            }, true);
        }

        private void onLogEntry(LogEntry entry)
        {
            if (entry.Level < LogLevel.Verbose)
                return;

            try
            {
                if (entry.Exception == null)
                {
                    // lines of the network log hold addresses with what the player searched for
                    if (entry.Target == LoggingTarget.Network)
                        return;

                    lock (sync)
                    {
                        recentLog.Enqueue(Anonymise($"{DateTime.Now:HH:mm:ss} {entry.Message}"));
                        while (recentLog.Count > max_log_lines)
                            recentLog.Dequeue();
                    }

                    return;
                }

                if (!SentryLogger.ShouldSubmitException(entry.Exception))
                    return;

                save(entry);
                sendWaiting();
            }
            catch
            {
                // an error here must not lead to another one.
            }
        }

        private void save(LogEntry entry)
        {
            var exception = entry.Exception!;

            while (exception is AggregateException aggregate && aggregate.InnerExceptions.Count == 1)
                exception = aggregate.InnerExceptions[0];

            string[] log;

            lock (sync)
            {
                // the same thing every frame is still one report.
                if (count >= max_per_session || !alreadySent.Add($"{exception.GetType()} {exception.StackTrace}"))
                    return;

                count++;
                log = recentLog.ToArray();
            }

            string[] waiting = storage.GetFiles(string.Empty, @"*.json").ToArray();
            if (waiting.Length >= max_waiting)
                return;

            using (var stream = storage.CreateFileSafely($"{Guid.NewGuid()}.json"))
            using (var writer = new StreamWriter(stream))
                writer.Write(JsonConvert.SerializeObject(CreateReport(exception, entry.Message, game.Version, describeState(), log)));
        }

        public static ClientErrorReport CreateReport(Exception exception, string message, string version, string state, IEnumerable<string> log) => new ClientErrorReport
        {
            Type = cut(exception.GetType().FullName ?? exception.GetType().Name, 200),
            Message = cut(Anonymise(message.Contains(exception.Message, StringComparison.Ordinal) ? message : $"{message} {exception.Message}"), 1000),
            Stack = cut(Anonymise(exception.ToString()), 16000),
            Context = cut($"{Anonymise(state)}\n\n{string.Join('\n', log)}", 4000),
            Version = cut(version, 64),
            System = cut($"{RuntimeInfo.OS} ({Environment.OSVersion.Version}), {Environment.ProcessorCount} threads", 128),
            Crash = message == @"An unhandled error has occurred.",
        };

        private string describeState()
        {
            try
            {
                var beatmap = game.Dependencies.Get<IBindable<WorkingBeatmap>>().Value.BeatmapInfo;
                var mods = game.Dependencies.Get<IBindable<IReadOnlyList<Mod>>>().Value;
                return $"Map: {beatmap} (id {beatmap.OnlineID}, {beatmap.Ruleset.ShortName})\nMods: {string.Join(' ', mods.Select(m => m.Acronym))}";
            }
            catch
            {
                return "The game was still starting.";
            }
        }

        /// <summary>
        /// Names of home folders are names of people.
        /// </summary>
        public static string Anonymise(string text)
        {
            string home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            return home.Length > 3 ? text.Replace(home, "~", StringComparison.OrdinalIgnoreCase) : text;
        }

        private static string cut(string text, int length) => text.Length <= length ? text : text[..length];

        private void sendWaiting()
        {
            if (api == null || apiState?.Value != APIState.Online)
                return;

            string? file;

            lock (sync)
            {
                if (sending)
                    return;

                file = storage.GetFiles(string.Empty, @"*.json").FirstOrDefault();
                if (file == null)
                    return;

                sending = true;
            }

            string report;

            using (var stream = storage.GetStream(file))
            using (var reader = new StreamReader(stream))
                report = reader.ReadToEnd();

            var request = new PostClientErrorRequest(report);
            request.Success += () => finish(file, true);
            // refused for good (4xx) or only not now?
            request.Failure += e => finish(file, e is APIException { StatusCode: >= System.Net.HttpStatusCode.BadRequest and < System.Net.HttpStatusCode.InternalServerError and not System.Net.HttpStatusCode.Unauthorized });
            api.Queue(request);
        }

        private void finish(string file, bool done)
        {
            if (done)
                storage.Delete(file);

            lock (sync)
                sending = false;

            if (done)
                sendWaiting();
        }

        public void Dispose()
        {
            Logger.NewEntry -= onLogEntry;
            GC.SuppressFinalize(this);
        }
    }
}
