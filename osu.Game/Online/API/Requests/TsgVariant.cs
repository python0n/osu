// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using osu.Game.Rulesets;
using osu.Game.Rulesets.Mods;

namespace osu.Game.Online.API.Requests
{
    /// <summary>
    /// TSG keeps separate rankings and statistics for plays with relax and autopilot.
    /// </summary>
    public enum TsgVariant
    {
        [Description("normal")]
        Normal,

        [Description("relax")]
        Relax,

        [Description("autopilot")]
        Autopilot,
    }

    public static class TsgVariantExtensions
    {
        /// <summary>
        /// Which rankings and statistics a play with the given mods belongs to. Selecting the mods is what switches between them, like in stable.
        /// </summary>
        public static TsgVariant GetTsgVariant(this IEnumerable<IMod> mods, IRulesetInfo ruleset)
        {
            var variant = TsgVariant.Normal;

            foreach (var mod in mods)
            {
                if (mod.Acronym == TsgVariant.Autopilot.GetAcronym())
                    variant = TsgVariant.Autopilot;
                else if (mod.Acronym == TsgVariant.Relax.GetAcronym() && variant == TsgVariant.Normal)
                    variant = TsgVariant.Relax;
            }

            return variant.ExistsFor(ruleset) ? variant : TsgVariant.Normal;
        }

        /// <summary>The mod which leads to this variant.</summary>
        public static string? GetAcronym(this TsgVariant variant) => variant switch
        {
            TsgVariant.Relax => "RX",
            TsgVariant.Autopilot => "AP",
            _ => null,
        };

        /// <summary>Every variant with statistics for a ruleset, the normal one first.</summary>
        public static IEnumerable<TsgVariant> GetTsgVariants(this IRulesetInfo ruleset) =>
            new[] { TsgVariant.Normal, TsgVariant.Relax, TsgVariant.Autopilot }.Where(v => v.ExistsFor(ruleset));

        public static bool ExistsFor(this TsgVariant variant, IRulesetInfo ruleset)
        {
            switch (variant)
            {
                case TsgVariant.Relax:
                    return ruleset.OnlineID != 3;

                case TsgVariant.Autopilot:
                    return ruleset.OnlineID == 0;

                default:
                    return true;
            }
        }
    }
}
