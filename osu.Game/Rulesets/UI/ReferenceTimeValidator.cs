// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;

namespace osu.Game.Rulesets.UI
{
    /// <summary>
    /// TSG: tells apart a clock which jumped to a wrong time from one which kept going while the game was too slow to follow it.
    /// </summary>
    internal class ReferenceTimeValidator
    {
        /// <summary>
        /// By how many milliseconds the clock can differ from the time which really passed.
        /// </summary>
        private const double max_difference = 500;

        private double? lastReferenceTime;
        private double lastRealTime;

        /// <summary>
        /// Checks a new time of the clock against the last one which was valid.
        /// </summary>
        /// <param name="referenceTime">The current time of the clock.</param>
        /// <param name="realTime">The current time of a clock which always runs at the normal speed.</param>
        /// <param name="rate">The rate at which the clock runs.</param>
        /// <returns>Whether the time can be trusted.</returns>
        public bool Validate(double referenceTime, double realTime, double rate)
        {
            if (lastReferenceTime is double last)
            {
                double expected = last + (realTime - lastRealTime) * rate;

                if (Math.Abs(referenceTime - expected) > max_difference)
                    return false;
            }

            lastReferenceTime = referenceTime;
            lastRealTime = realTime;
            return true;
        }

        /// <summary>
        /// Accepts any time as the next one, for when the clock did not run for a while.
        /// </summary>
        public void Reset() => lastReferenceTime = null;
    }
}
