// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using System.Collections.Generic;
using System.Linq;
using osu.Game.Online.API;
using osu.Game.Online.Multiplayer;
using osu.Game.Online.Rooms;

namespace osu.Game.Screens.OnlinePlay.Multiplayer
{
    /// <summary>
    /// What a room can use so that players of osu!(stable) are able to join it. Only TSG has such rooms.
    /// </summary>
    public static class SharedRoomRules
    {
        private static readonly string[] speed = { "DT", "NC", "HT" };
        private static readonly string[] common = { "NF", "EZ", "HD", "HR", "SD", "PF", "FL" };

        private static readonly string[][] by_ruleset =
        {
            new[] { "SO", "RX", "AP" },
            new[] { "RX" },
            new[] { "RX" },
            new[] { "FI", "MR", "4K", "5K", "6K", "7K", "8K", "9K" },
        };

        /// <summary>
        /// Whether stable has this mod.
        /// </summary>
        public static bool HasMod(int ruleset, string acronym)
            => acronym == "CL" || speed.Contains(acronym) || canBeFree(ruleset, acronym);

        /// <summary>
        /// What makes a room one that stable can't join, or null when there is no such thing.
        /// </summary>
        public static string? FindProblem(IEnumerable<PlaylistItem> playlist, QueueMode queueMode, TimeSpan autoStart, bool autoSkip)
        {
            if (queueMode != QueueMode.HostOnly)
                return "In stable only the host picks maps.";

            if (autoStart > TimeSpan.Zero)
                return "Stable does not have auto start.";

            if (autoSkip)
                return "Stable does not have auto skip.";

            var items = playlist.ToArray();

            if (items.Length > 1)
                return "Stable plays one map at a time.";

            return items.Select(findProblem).FirstOrDefault(p => p != null);
        }

        private static string? findProblem(PlaylistItem item)
        {
            if (item.RulesetID < 0 || item.RulesetID >= by_ruleset.Length)
                return "Stable does not have this ruleset.";

            if (item.Freestyle)
                return "Stable does not have freestyle.";

            foreach (APIMod mod in item.RequiredMods)
            {
                if (!HasMod(item.RulesetID, mod.Acronym))
                    return $"Stable does not have {mod.Acronym}.";

                if (mod.Settings.Count > 0)
                    return $"Stable has {mod.Acronym} only without own settings.";
            }

            string[] free = item.AllowedMods.Select(m => m.Acronym).Where(m => m != "CL").ToArray();

            if (free.Length == 0)
                return null;

            // choosing all of them is fine, players just get those which stable has
            if (!free.Any(m => canBeFree(item.RulesetID, m)))
                return "Stable does not have these free mods.";

            if (item.RequiredMods.Any(m => m.Acronym != "CL" && !speed.Contains(m.Acronym)))
                return "With free mods stable can require only DT, NC or HT.";

            return null;
        }

        private static bool canBeFree(int ruleset, string acronym)
            => common.Contains(acronym) || (ruleset >= 0 && ruleset < by_ruleset.Length && by_ruleset[ruleset].Contains(acronym));
    }
}
