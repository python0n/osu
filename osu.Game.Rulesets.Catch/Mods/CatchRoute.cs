// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using System.Collections.Generic;
using System.Linq;
using osu.Game.Rulesets.Catch.Beatmaps;
using osu.Game.Rulesets.Catch.Objects;
using osu.Game.Rulesets.Objects;

namespace osu.Game.Rulesets.Catch.Mods
{
    /// <summary>
    /// What is still to be caught and from where, for the cheats. It comes from the beatmap and not from the screen, so the approach rate changes nothing.
    /// </summary>
    public class CatchRoute
    {
        /// <summary>
        /// A part of the playfield from which some fruit in a row can be caught without moving.
        /// </summary>
        public readonly record struct Stand(float Left, float Right, int First, int Last)
        {
            /// <summary>Whether it is for more than one fruit.</summary>
            public bool ForMany => Last > First;

            /// <summary>How far to the right it is, negative when it is to the left, 0 inside.</summary>
            public float From(float x) => x < Left ? Left - x : x > Right ? Right - x : 0;
        }

        private readonly PalpableCatchHitObject[] fruit;
        private readonly PalpableCatchHitObject[] bananas;

        private double lastTime = double.NegativeInfinity;

        public CatchRoute(IEnumerable<HitObject> hitObjects)
        {
            var all = CatchBeatmap.GetPalpableObjects(hitObjects).OrderBy(h => h.StartTime).ToArray();
            fruit = all.Where(h => h is not Banana).ToArray();
            bananas = all.Where(h => h is Banana).ToArray();
        }

        /// <summary>What has to be caught in this very moment, since the last time this was asked.</summary>
        public ReadOnlySpan<PalpableCatchHitObject> TakeDue(double time)
        {
            double since = lastTime;
            lastTime = time;

            if (since >= time || double.IsNegativeInfinity(since))
                return default;

            int first = after(fruit, since);
            int count = after(fruit, time) - first;
            if (count > 0)
                return fruit.AsSpan(first, count);

            first = after(bananas, since);
            return bananas.AsSpan(first, after(bananas, time) - first);
        }

        /// <summary>The part of the plate which is left alone when there is enough of it.</summary>
        private const float margin = 0.06f;

        /// <summary>
        /// The next places to stand in, each for as much fruit as possible. Bananas only when there is nothing else.
        /// </summary>
        /// <param name="x">Where the catcher is.</param>
        /// <param name="time">The current time.</param>
        /// <param name="ahead">How far into the future to look.</param>
        /// <param name="reach">How far from its middle the plate may be used.</param>
        /// <param name="speed">How fast the catcher can get, in pixels per millisecond. Fruit which would make it impossible to be in time is left for the next place.</param>
        public IEnumerable<Stand> GetStands(float x, double time, double ahead, float reach, double speed)
        {
            var objects = getWaiting(time, ahead);
            int next = after(objects, time);

            while (next < objects.Length && objects[next].StartTime <= time + ahead)
            {
                float left = objects[next].EffectiveX - reach;
                float right = objects[next].EffectiveX + reach;
                int last = next;

                for (int i = next + 1; i < objects.Length && objects[i].StartTime <= time + ahead; i++)
                {
                    float newLeft = Math.Max(left, objects[i].EffectiveX - reach);
                    float newRight = Math.Min(right, objects[i].EffectiveX + reach);

                    if (newLeft > newRight || Math.Max(newLeft - x, x - newRight) > speed * (objects[i].StartTime - time))
                        break;

                    left = newLeft;
                    right = newRight;
                    last = i;
                }

                // not on the very edge, but some patterns are as wide as the plate and leave only a pixel.
                float inside = Math.Min(reach * margin, (right - left) * 0.5f);
                left += inside;
                right -= inside;

                yield return new Stand(left, right, next, last);

                // the way to the next place starts here.
                x = Math.Clamp(x, left, right);
                next = last + 1;
            }
        }

        /// <summary>
        /// How fast the catcher has to move in a direction to be in time for everything in the next place which is there, 0 when nothing is
        /// or when something else has to be caught first and going there would leave it behind.
        /// </summary>
        /// <remarks>The reach is for the place where the catcher goes, half of the whole plate for the fruit which comes first.</remarks>
        public double GetNeededSpeed(float x, int direction, double time, double ahead, float reach, float plate, double speed)
        {
            var objects = getWaiting(time, ahead);

            foreach (var stand in GetStands(x, time, ahead, reach, speed))
            {
                if (stand.From(x) * direction <= 0)
                    continue;

                for (int i = after(objects, time); i < stand.First; i++)
                {
                    double left = objects[i].StartTime - time;
                    double distance = (objects[i].EffectiveX - x) * direction;

                    // too far away to matter.
                    if (Math.Abs(distance) - plate > speed * left)
                        continue;

                    if (distance + plate < speed * left)
                        return 0;
                }

                double needed = 0;

                for (int i = stand.First; i <= stand.Last; i++)
                {
                    float distance = (objects[i].EffectiveX - x) * direction - reach;
                    if (distance > 0)
                        needed = Math.Max(needed, distance / Math.Max(1, objects[i].StartTime - time));
                }

                return needed;
            }

            return 0;
        }

        private PalpableCatchHitObject[] getWaiting(double time, double ahead)
        {
            int next = after(fruit, time);
            return next < fruit.Length && fruit[next].StartTime <= time + ahead ? fruit : bananas;
        }

        /// <summary>The first one after a moment.</summary>
        private static int after(PalpableCatchHitObject[] objects, double time)
        {
            int low = 0, high = objects.Length;

            while (low < high)
            {
                int middle = (low + high) / 2;
                if (objects[middle].StartTime <= time)
                    low = middle + 1;
                else
                    high = middle;
            }

            return low;
        }
    }
}
