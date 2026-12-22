// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System.ComponentModel;
using osu.Game.Rulesets;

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
