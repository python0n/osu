// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using osu.Framework.Bindables;
using osu.Framework.Extensions;
using osu.Framework.Graphics.Sprites;
using osu.Framework.Localisation;
using osu.Game.Configuration;
using osu.Game.Graphics;
using osu.Game.Rulesets.Mods;
using osu.Game.Rulesets.Objects;
using osu.Game.Rulesets.Osu.Objects;
using osu.Game.Rulesets.Osu.Objects.Drawables;
using osu.Game.Rulesets.Osu.UI;
using osu.Game.Rulesets.UI;
using osu.Game.Screens.Play;
using osuTK;
using static osu.Game.Input.Handlers.ReplayInputHandler;

namespace osu.Game.Rulesets.Osu.Mods
{
    /// <summary>
    /// Taps for the player, with key presses like any others: they are in the replay and on the key counter, and the score counts like a normal one.
    /// Has nothing to do with <see cref="OsuModRelax"/>, which is a mod with a score multiplier and pp of its own.
    /// </summary>
    public class OsuModRelaxCheat : Mod, ICheatMod, IUpdatableByPlayfield, IApplicableToDrawableRuleset<OsuHitObject>, IApplicableToPlayer
    {
        public override string Name => "Relax Cheat";
        public override string Acronym => "RXC";
        public override IconUsage? Icon => OsuIcon.ModTsgRelaxCheat;
        public override ModType Type => ModType.Cheats;
        public override LocalisableString Description => "The client taps, you only aim.";
        public override bool Ranked => true; // in rankings of its own
        public override bool ValidForMultiplayer => false;
        public override bool ValidForMultiplayerAsFreeMod => false;

        public override Type[] IncompatibleMods => new[]
        {
            typeof(ModRelax), typeof(OsuModAutopilot), typeof(ModAutoplay), typeof(OsuModAlternate), typeof(OsuModSingleTap)
        };

        [SettingSource("Playstyle", "Which keys are used for tapping.", 0)]
        public Bindable<RelaxPlaystyle> Playstyle { get; } = new Bindable<RelaxPlaystyle>(RelaxPlaystyle.Mixed);

        [SettingSource("Primary key", "The key for singletapping, and the first one of a stream.", 1)]
        public Bindable<RelaxKey> PrimaryKey { get; } = new Bindable<RelaxKey>();

        public override IEnumerable<(LocalisableString setting, LocalisableString value)> SettingDescription
        {
            get
            {
                yield return ("Playstyle", Playstyle.Value.GetDescription());
                yield return ("Primary key", PrimaryKey.Value.ToString());
            }
        }

        /// <summary>How early a tap may come when the cursor is about to leave the circle.</summary>
        private const double leniency = 12;

        /// <summary>The longest time a key is held for a circle.</summary>
        private const double hold_time = 50;

        /// <summary>When a tap did not hit its circle, how long until the next try.</summary>
        private const double retry_time = 25;

        /// <summary>Taps closer than this (in real time) are a stream, about 1/4 at 115 BPM or 1/2 at 230 BPM.</summary>
        private const double stream_gap = 130;

        private OsuInputManager inputManager = null!;
        private bool active;

        private bool isDown;
        private double releaseTime;
        private OsuAction lastKey;
        private double lastTapTime = double.NegativeInfinity;
        private DrawableHitCircle? lastTarget;

        private Vector2? lastPosition;
        private double lastTime;

        public void ApplyToDrawableRuleset(DrawableRuleset<OsuHitObject> drawableRuleset) => inputManager = ((DrawableOsuRuleset)drawableRuleset).KeyBindingInputManager;

        public void ApplyToPlayer(Player player)
        {
            // a replay already has the taps in it.
            active = inputManager.ReplayInputHandler == null;

            if (active)
                inputManager.AllowGameplayInputs = false;
        }

        public void Update(Playfield playfield)
        {
            if (!active)
                return;

            double time = playfield.Clock.CurrentTime;
            Vector2 position = playfield.ScreenSpaceToGamefield(inputManager.CurrentState.Mouse.Position);
            Vector2 velocity = lastPosition is Vector2 last && time > lastTime ? (position - last) / (float)(time - lastTime) : Vector2.Zero;

            DrawableHitCircle? target = null;
            bool hold = false;
            double nextStart = double.PositiveInfinity;

            foreach (var h in playfield.HitObjectContainer.AliveObjects.OfType<DrawableOsuHitObject>())
            {
                double start = h.HitObject.StartTime;

                if (time < start - leniency)
                {
                    nextStart = Math.Min(nextStart, start);
                    continue;
                }

                if (h.AllJudged || time > Math.Max(h.HitObject.GetEndTime(), start + h.HitObject.MaximumJudgementOffset))
                    continue;

                switch (h)
                {
                    case DrawableHitCircle circle:
                        if (shouldTap(circle))
                            target ??= circle;
                        break;

                    case DrawableSlider slider:
                        if (!slider.HeadCircle.Judged && shouldTap(slider.HeadCircle))
                            target ??= slider.HeadCircle;

                        // once held, held until the end.
                        if (time >= start && time <= slider.HitObject.EndTime)
                            hold |= isDown || slider.SliderInputManager.IsMouseInFollowArea(slider.Tracking.Value);
                        break;

                    case DrawableSpinner spinner:
                        hold |= time >= start && time <= spinner.HitObject.EndTime && spinner.HitObject.SpinsRequired > 0;
                        break;
                }
            }

            if (target != null)
                tap(target);
            else if (hold && !isDown)
                tap(null);
            else if (isDown && !hold && time >= releaseTime)
                release();

            lastPosition = position;
            lastTime = time;

            bool shouldTap(DrawableHitCircle circle)
            {
                if (circle.Judged || !circle.HitArea.IsHovered || !circle.HitObject.HitWindows.CanBeHit(time - circle.HitObject.StartTime))
                    return false;

                if (circle == lastTarget && Math.Abs(time - lastTapTime) < retry_time)
                    return false;

                double untilStart = circle.HitObject.StartTime - time;

                if (untilStart <= 0)
                    return true;

                // on time is better, but not if the cursor is gone by then.
                Vector2 expected = position + velocity * (float)untilStart;
                return Vector2.Distance(expected, circle.HitObject.StackedPosition) > circle.HitObject.Radius * circle.HitArea.Scale.X;
            }

            void tap(DrawableHitCircle? circle)
            {
                release();

                var primary = PrimaryKey.Value == RelaxKey.K1 ? OsuAction.LeftButton : OsuAction.RightButton;
                var secondary = PrimaryKey.Value == RelaxKey.K1 ? OsuAction.RightButton : OsuAction.LeftButton;

                bool alternate = Playstyle.Value switch
                {
                    RelaxPlaystyle.Alternate => true,
                    RelaxPlaystyle.Singletap => false,
                    _ => time - lastTapTime < stream_gap * playfield.Clock.Rate,
                };

                lastKey = alternate && lastKey == primary && !double.IsNegativeInfinity(lastTapTime) ? secondary : primary;
                lastTapTime = time;
                lastTarget = circle;

                // the key has to be up before the next circle, also when singletapping fast.
                releaseTime = time + Math.Min(hold_time, Math.Max(0, nextStart - time) / 2);

                isDown = true;
                apply(lastKey);
            }

            void release()
            {
                if (!isDown)
                    return;

                isDown = false;
                apply();
            }
        }

        private void apply(params OsuAction[] pressed) =>
            new ReplayState<OsuAction> { PressedActions = pressed.ToList() }.Apply(inputManager.CurrentState, inputManager);
    }

    public enum RelaxPlaystyle
    {
        [Description("Singletap, streams alternated")]
        Mixed,

        Alternate,
        Singletap,
    }

    public enum RelaxKey
    {
        K1,
        K2,
    }
}
