// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using System.Collections.Generic;
using System.Linq;
using osu.Framework.Localisation;
using osu.Game.Rulesets.Mods;
using osu.Game.Rulesets.Scoring;
using osu.Game.Rulesets.Taiko.Objects;
using osu.Game.Rulesets.Taiko.Objects.Drawables;
using osu.Game.Rulesets.Taiko.UI;
using osu.Game.Rulesets.UI;
using osu.Game.Screens.Play;

namespace osu.Game.Rulesets.Taiko.Mods
{
    /// <summary>
    /// Any key hits the next note in its colour, big notes with both keys. Keys which would miss do nothing.
    /// </summary>
    public class TaikoModRelaxCheat : ModRelaxCheat, IUpdatableByPlayfield, IApplicableToDrawableRuleset<TaikoHitObject>, IApplicableToPlayer, IInputTranslator<TaikoAction>
    {
        public override LocalisableString Description => "Every key is the right one.";
        public override Type[] IncompatibleMods => base.IncompatibleMods.Append(typeof(TaikoModSingleTap)).ToArray();

        /// <summary>How long a key is held, in real time.</summary>
        private const double hold_time = 40;

        private TaikoInputManager inputManager = null!;
        private Playfield playfield = null!;

        /// <summary>Pressed keys and when to let them go.</summary>
        private readonly Dictionary<TaikoAction, double> held = new Dictionary<TaikoAction, double>();

        private bool lastWasRight;
        private bool lastWasRim;

        /// <summary>The key of the player which could not be used right away, see <see cref="press"/>.</summary>
        private TaikoAction? repeat;

        public void ApplyToDrawableRuleset(DrawableRuleset<TaikoHitObject> drawableRuleset)
        {
            inputManager = ((DrawableTaikoRuleset)drawableRuleset).KeyBindingInputManager;
            playfield = drawableRuleset.Playfield;
        }

        public void ApplyToPlayer(Player player)
        {
            // a replay already has the right keys in it.
            if (inputManager.ReplayInputHandler == null)
                inputManager.InputTranslator = this;
        }

        public void OnKeyPressed(TaikoAction key) => press(key);

        public void OnKeyReleased(TaikoAction key)
        {
        }

        public void Update(Playfield playfield)
        {
            double time = playfield.Time.Current;

            foreach (var key in held.Where(k => time >= k.Value).Select(k => k.Key).ToArray())
                release(key);

            if (repeat is TaikoAction waiting)
            {
                repeat = null;
                press(waiting);
            }
        }

        private void press(TaikoAction key)
        {
            double time = playfield.Time.Current;
            bool tooLateForPrevious = false;

            foreach (var h in playfield.HitObjectContainer.AliveObjects)
            {
                switch (h)
                {
                    case DrawableDrumRoll roll:
                        if (roll.NestedHitObjects.OfType<DrawableDrumRollTick>().Any(t => !t.Judged && Math.Abs(time - t.HitObject.StartTime) <= t.HitObject.HitWindow))
                        {
                            hold(sideOf(lastWasRim));
                            return;
                        }

                        break;

                    case DrawableSwell swell:
                        if (!swell.AllJudged && time >= swell.HitObject.StartTime && time <= swell.HitObject.EndTime)
                        {
                            hold(sideOf(!lastWasRim));
                            return;
                        }

                        break;

                    case DrawableHit hit:
                        if (hit.Judged)
                            break;

                        double offset = time - hit.HitObject.StartTime;
                        var result = hit.HitObject.HitWindows.ResultFor(offset);

                        if (result.IsHit())
                        {
                            bool rim = hit.HitObject.Type == HitType.Rim;

                            if (tooLateForPrevious)
                            {
                                // the previous note is already lost, but it takes the first key. This one gets the next.
                                hold(sideOf(rim));
                                repeat = key;
                            }
                            else if (hit.HitObject.IsStrong)
                                hold(rim ? TaikoAction.LeftRim : TaikoAction.LeftCentre, rim ? TaikoAction.RightRim : TaikoAction.RightCentre);
                            else
                                hold(sideOf(rim));

                            return;
                        }

                        if (offset < 0)
                        {
                            // too early: a miss close to the note, only the sound of the drum further away.
                            if (result == HitResult.None && !tooLateForPrevious)
                                hold(key);

                            return;
                        }

                        tooLateForPrevious |= result != HitResult.None;
                        break;
                }
            }

            if (!tooLateForPrevious)
                hold(key);

            // keys alternate, like those of a player.
            TaikoAction sideOf(bool rim) => (rim, lastWasRight) switch
            {
                (true, true) => TaikoAction.LeftRim,
                (true, false) => TaikoAction.RightRim,
                (false, true) => TaikoAction.LeftCentre,
                (false, false) => TaikoAction.RightCentre,
            };

            void hold(params TaikoAction[] keys)
            {
                // a key has to be up for a while before it can be pressed again, otherwise that is not in the replay.
                var stillDown = keys.Where(held.ContainsKey).ToArray();

                if (stillDown.Length > 0)
                {
                    foreach (var k in stillDown)
                        release(k);

                    repeat = key;
                    return;
                }

                foreach (var k in keys)
                {
                    held[k] = time + hold_time * playfield.Clock.Rate;
                    inputManager.PressTranslated(k);
                }

                lastWasRight = keys[^1] is TaikoAction.RightCentre or TaikoAction.RightRim;
                lastWasRim = keys[^1] is TaikoAction.LeftRim or TaikoAction.RightRim;
            }
        }

        private void release(TaikoAction key)
        {
            held.Remove(key);
            inputManager.ReleaseTranslated(key);
        }
    }
}
