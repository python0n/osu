// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System.Collections.Generic;
using System.Linq;
using osu.Framework.Graphics;
using osu.Game.Rulesets.UI;

namespace osu.Game.Tests.Visual
{
    /// <summary>
    /// Presses keys like a player would, at given times of the gameplay clock. Has to be added to the input manager of the ruleset.
    /// </summary>
    public partial class TimedKeyPresser<T> : Component
        where T : struct
    {
        private readonly Queue<(double time, T key, bool down)> events;

        private RulesetInputManager<T> inputManager = null!;

        /// <param name="presses">When a key is pressed, and for how long.</param>
        public TimedKeyPresser(IEnumerable<(double time, T key, double length)> presses)
        {
            events = new Queue<(double, T, bool)>(presses.SelectMany(p => new[] { (p.time, p.key, true), (p.time + p.length, p.key, false) }).OrderBy(p => p.Item1));
        }

        protected override void LoadComplete()
        {
            base.LoadComplete();
            inputManager = (RulesetInputManager<T>)GetContainingInputManager()!;
        }

        protected override void Update()
        {
            base.Update();

            while (events.TryPeek(out var next) && Time.Current >= next.time)
            {
                events.Dequeue();

                if (next.down)
                    inputManager.KeyBindingContainer.TriggerPressed(next.key);
                else
                    inputManager.KeyBindingContainer.TriggerReleased(next.key);
            }
        }
    }
}
