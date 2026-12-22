// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System.Collections.Generic;
using System.Linq;
using osu.Game.Beatmaps;

namespace osu.Game.Rulesets.Mods
{
    /// <summary>
    /// A cheat which TSG allows openly. Plays with any of these have rankings of their own.
    /// </summary>
    public interface ICheatMod
    {
    }

    /// <summary>
    /// A cheat which keeps another mod selected (and counted), but takes away what it does during a play.
    /// </summary>
    public interface IRemovesMod : ICheatMod
    {
        bool Removes(Mod mod);
    }

    /// <summary>
    /// A cheat which has the last word on the difficulty, after every other mod.
    /// </summary>
    public interface IOverridesDifficulty : ICheatMod
    {
        void OverrideDifficulty(BeatmapDifficulty difficulty, IReadOnlyList<Mod> mods);
    }

    public static class CheatModExtensions
    {
        /// <summary>
        /// Mods which should have an effect during a play.
        /// </summary>
        public static IReadOnlyList<Mod> WithoutRemoved(this IReadOnlyList<Mod> mods)
        {
            var removers = mods.OfType<IRemovesMod>().ToArray();
            return removers.Length == 0 ? mods : mods.Where(m => !removers.Any(r => r.Removes(m))).ToArray();
        }

        /// <summary>
        /// Mods which count for star rating and pp: the same as without cheats, but at the real speed of the map.
        /// </summary>
        public static IEnumerable<Mod> WithoutUncountedCheats(this IEnumerable<Mod> mods) => mods.Where(m => m is not ICheatMod || m is IApplicableToRate);
    }
}
