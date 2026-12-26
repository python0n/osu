// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using System.Collections.Concurrent;
using System.Linq;
using osu.Framework.Logging;
using osu.Game.Database;
using osu.Game.Online.API;
using osu.Game.Online.API.Requests;
using osu.Game.Online.API.Requests.Responses;

namespace osu.Game.Beatmaps
{
    /// <summary>
    /// TSG: finds the online ID of a difficulty which lost it, because the server did not answer during its import.
    /// Without the ID the difficulty has no status or leaderboard, and scores on it are not submitted.
    /// </summary>
    public static class MissingOnlineInfo
    {
        /// <summary>
        /// Hashes of files the server does not know, not asked about again until the next start of the game.
        /// </summary>
        private static readonly ConcurrentDictionary<string, bool> unknown = new ConcurrentDictionary<string, bool>();

        public static bool IsMissing(BeatmapInfo beatmap)
            => beatmap.OnlineID <= 0 && beatmap.Status != BeatmapOnlineStatus.LocallyModified && !string.IsNullOrEmpty(beatmap.MD5Hash);

        /// <summary>
        /// Asks the server about the file of a difficulty and saves what it says in the local database.
        /// This blocks, so it should not be called from the update thread.
        /// </summary>
        /// <returns>The difficulty as the server knows it, or <c>null</c> when it does not or cannot be asked.</returns>
        public static APIBeatmap? Find(BeatmapInfo beatmap, IAPIProvider api, RealmAccess realm)
        {
            if (api.State.Value != APIState.Online || unknown.ContainsKey(beatmap.MD5Hash))
                return null;

            // only the hash: the name of a file can be the same in another version of the map.
            var request = new GetBeatmapRequest(md5Hash: beatmap.MD5Hash);

            try
            {
                api.Perform(request);
            }
            catch (Exception e)
            {
                Logger.Log($"Lookup of {beatmap} by its hash failed: {e.Message}", LoggingTarget.Network);
                return null;
            }

            var online = request.Response;

            if (online == null || online.OnlineID <= 0 || online.MD5Hash != beatmap.MD5Hash)
            {
                if (request.NotFound)
                    unknown.TryAdd(beatmap.MD5Hash, true);
                return null;
            }

            Guid id = beatmap.ID;
            realm.Write(r =>
            {
                if (r.Find<BeatmapInfo>(id) is BeatmapInfo local && local.MD5Hash == online.MD5Hash)
                    Apply(local, online);
            });

            Logger.Log($"Found the lost online ID of {beatmap}: {online.OnlineID}", LoggingTarget.Database);
            return online;
        }

        /// <summary>
        /// Finds the current version of a difficulty whose file is too old for the server to know.
        /// Only looks inside of the same map, and only at a difficulty with the same name by the same mapper.
        /// </summary>
        public static APIBeatmap? FindNewerVersion(BeatmapInfo beatmap, APIBeatmapSet onlineSet)
        {
            if (!IsMissing(beatmap) || beatmap.BeatmapSet is not BeatmapSetInfo set || set.OnlineID != onlineSet.OnlineID)
                return null;

            if (!string.Equals(beatmap.Metadata.Author.Username, onlineSet.AuthorString, StringComparison.OrdinalIgnoreCase))
                return null;

            var candidates = onlineSet.Beatmaps.Where(b => b.OnlineID > 0
                                                           && b.RulesetID == beatmap.Ruleset.OnlineID
                                                           && b.DifficultyName == beatmap.DifficultyName
                                                           && set.Beatmaps.All(other => other.OnlineID != b.OnlineID)).ToArray();

            return candidates.Length == 1 ? candidates[0] : null;
        }

        /// <summary>
        /// Links an old file with its current version on the server, which makes the game offer an update.
        /// The status stays unknown until then, because it is the status of a different file.
        /// </summary>
        public static void ApplyNewerVersion(BeatmapInfo beatmap, APIBeatmap online)
        {
            beatmap.OnlineID = online.OnlineID;
            beatmap.OnlineMD5Hash = online.MD5Hash;
            beatmap.LastOnlineUpdate = online.LastUpdated;
        }

        public static void Apply(BeatmapInfo beatmap, APIBeatmap online)
        {
            beatmap.OnlineID = online.OnlineID;
            beatmap.OnlineMD5Hash = online.MD5Hash;
            beatmap.LastOnlineUpdate = online.LastUpdated;
            beatmap.Status = online.Status;

            if (beatmap.BeatmapSet is BeatmapSetInfo set)
            {
                if (set.OnlineID <= 0)
                    set.OnlineID = online.OnlineBeatmapSetID;
                if (set.Status == BeatmapOnlineStatus.None && online.BeatmapSet != null)
                    set.Status = online.BeatmapSet.Status;
            }
        }
    }
}
