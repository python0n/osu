// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System.Collections.Generic;
using System.Linq;
using osu.Game.Rulesets.Catch.Objects;
using osu.Game.Rulesets.Catch.Objects.Drawables;
using osu.Game.Rulesets.Objects.Drawables;
using osu.Game.Rulesets.UI;

namespace osu.Game.Rulesets.Catch.Mods
{
    /// <summary>
    /// What is still to be caught, for the cheats.
    /// </summary>
    internal static class CatchTargets
    {
        /// <summary>
        /// Everything on the screen which was not judged yet, the next one first. Bananas only when there is nothing else.
        /// </summary>
        public static IEnumerable<PalpableCatchHitObject> GetTargets(this Playfield playfield)
        {
            var waiting = playfield.HitObjectContainer.AliveObjects
                                   .SelectMany(h => h.NestedHitObjects.Count > 0 ? h.NestedHitObjects : (IEnumerable<DrawableHitObject>)new[] { h })
                                   .OfType<DrawablePalpableCatchHitObject>()
                                   .Where(h => !h.Judged)
                                   .Select(h => h.HitObject)
                                   .OrderBy(h => h.StartTime)
                                   .ToArray();

            var fruit = waiting.Where(h => h is not Banana).ToArray();
            return fruit.Length > 0 ? fruit : waiting;
        }
    }
}
