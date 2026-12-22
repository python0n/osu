// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using osu.Game.Rulesets;
using osu.Game.Rulesets.Mods;

namespace osu.Game.Online.API.Requests
{
    /// <summary>
    /// TSG keeps separate rankings and statistics for plays with relax, autopilot and cheats.
    /// </summary>
    public enum TsgVariant
    {
        [Description("normal")]
        Normal,

        [Description("relax")]
        Relax,

        [Description("autopilot")]
        Autopilot,

        [Description("cheat")]
        Cheat,

        /// <summary>Cheats together with the relax mod, with the pp of relax. The relax cheat alone belongs to <see cref="Cheat"/>.</summary>
        [Description("cheat + relax")]
        CheatRelax,
    }

    public static class TsgVariantExtensions
    {
        /// <summary>
        /// Which rankings and statistics a play with the given mods belongs to. Selecting the mods is what switches between them, like in stable.
        /// </summary>
        public static TsgVariant GetTsgVariant(this IEnumerable<IMod> mods, IRulesetInfo ruleset)
        {
            var variant = TsgVariant.Normal;
            bool cheats = false;

            foreach (var mod in mods)
            {
                cheats |= mod is ICheatMod;

                if (mod.Acronym == TsgVariant.Autopilot.GetAcronym())
                    variant = TsgVariant.Autopilot;
                else if (mod.Acronym == TsgVariant.Relax.GetAcronym() && variant == TsgVariant.Normal)
                    variant = TsgVariant.Relax;
            }

            if (cheats)
                variant = variant == TsgVariant.Relax ? TsgVariant.CheatRelax : TsgVariant.Cheat;

            return variant.ExistsFor(ruleset) ? variant : TsgVariant.Normal;
        }

        /// <summary>The mod which has to be selected for this variant, <c>null</c> when there is none in particular.</summary>
        public static string? GetAcronym(this TsgVariant variant) => variant switch
        {
            TsgVariant.Relax or TsgVariant.CheatRelax => "RX",
            TsgVariant.Autopilot => "AP",
            _ => null,
        };

        /// <summary>Every variant with statistics for a ruleset, the normal one first.</summary>
        public static IEnumerable<TsgVariant> GetTsgVariants(this IRulesetInfo ruleset) =>
            Enum.GetValues<TsgVariant>().Where(v => v.ExistsFor(ruleset));

        public static bool ExistsFor(this TsgVariant variant, IRulesetInfo ruleset)
        {
            switch (variant)
            {
                case TsgVariant.Relax:
                    return ruleset.OnlineID != 3;

                case TsgVariant.Autopilot:
                case TsgVariant.Cheat:
                case TsgVariant.CheatRelax:
                    return ruleset.OnlineID == 0;

                default:
                    return true;
            }
        }
    }
}
