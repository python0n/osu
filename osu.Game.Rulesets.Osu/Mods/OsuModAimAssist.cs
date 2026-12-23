// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using osu.Framework.Bindables;
using osu.Framework.Extensions;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Sprites;
using osu.Framework.Localisation;
using osu.Framework.Utils;
using osu.Game.Configuration;
using osu.Game.Graphics;
using osu.Game.Rulesets.Mods;
using osu.Game.Rulesets.Objects;
using osu.Game.Rulesets.Osu.Objects;
using osu.Game.Rulesets.Osu.Objects.Drawables;
using osu.Game.Rulesets.UI;
using osu.Game.Screens.Play;
using osuTK;

namespace osu.Game.Rulesets.Osu.Mods
{
    /// <summary>
    /// Helps with aim. The cursor on screen, in the replay and for judging is the helped one, so a replay looks like the play did.
    /// </summary>
    public class OsuModAimAssist : Mod, ICheatMod, IUpdatableByPlayfield, IApplicableToDrawableRuleset<OsuHitObject>, IApplicableToPlayer
    {
        public override string Name => "Aim Assist";
        public override string Acronym => "AA";
        public override IconUsage? Icon => OsuIcon.ModTsgAimAssist;
        public override ModType Type => ModType.Cheats;
        public override LocalisableString Description => "Helps the cursor hit the circles.";
        public override bool Ranked => true; // in rankings of its own
        public override bool ValidForMultiplayer => false;
        public override bool ValidForMultiplayerAsFreeMod => false;

        public override Type[] IncompatibleMods => new[]
        {
            typeof(OsuModAutopilot), typeof(ModAutoplay), typeof(OsuModMagnetised), typeof(OsuModRepel), typeof(OsuModWiggle), typeof(OsuModTransform), typeof(OsuModDepth)
        };

        [SettingSource("Type", "Aim Correction: the cursor is yours, clicks near a circle count. V1: a magnet to tune yourself. V2: a simple magnet. V3: a magnet which works only while you move.", 0)]
        public Bindable<AimAssistType> AssistType { get; } = new Bindable<AimAssistType>(AimAssistType.V2);

        [SettingSource("Power", "How strong the help is. For Aim Correction: how far from a circle a click still counts.", 1)]
        public BindableFloat Power { get; } = new BindableFloat(0.5f) { MinValue = 0, MaxValue = 1, Precision = 0.01f };

        [SettingSource("Slider assist power", "How strongly the cursor is kept on the slider ball. Not for Aim Correction.", 2)]
        public BindableFloat SliderPower { get; } = new BindableFloat(0.5f) { MinValue = 0, MaxValue = 1, Precision = 0.01f };

        [SettingSource("V1: acceleration", "How early the pull gets to its full strength on the way to a circle.", 3)]
        public BindableFloat Acceleration { get; } = new BindableFloat(1) { MinValue = 0.2f, MaxValue = 4, Precision = 0.1f };

        [SettingSource("V1: FOV", "From how far away a circle pulls, for a jump of average length. Longer jumps get more.", 4)]
        public BindableFloat Fov { get; } = new BindableFloat(120) { MinValue = 20, MaxValue = 400, Precision = 5 };

        [SettingSource("V1: smallest FOV", "The FOV is never smaller than this.", 5)]
        public BindableFloat MinFov { get; } = new BindableFloat(60) { MinValue = 20, MaxValue = 400, Precision = 5 };

        [SettingSource("V1: largest FOV", "The FOV is never larger than this.", 6)]
        public BindableFloat MaxFov { get; } = new BindableFloat(240) { MinValue = 20, MaxValue = 400, Precision = 5 };

        public override IEnumerable<(LocalisableString setting, LocalisableString value)> SettingDescription
        {
            get
            {
                yield return ("Type", AssistType.Value.GetDescription());
                yield return ("Power", $"{Power.Value:P0}");

                if (AssistType.Value != AimAssistType.Correction)
                    yield return ("Slider assist power", $"{SliderPower.Value:P0}");

                if (AssistType.Value == AimAssistType.V1)
                {
                    yield return ("Acceleration", FormattableString.Invariant($"{Acceleration.Value:0.#}"));
                    yield return ("FOV", FormattableString.Invariant($"{Fov.Value:0} ({MinFov.Value:0}-{MaxFov.Value:0})"));
                }
            }
        }

        /// <summary>A jump which gets exactly <see cref="Fov"/>, in osu! pixels.</summary>
        private const float average_jump = 150;

        /// <summary>The help comes and goes over about this many milliseconds, so the cursor does not teleport.</summary>
        private const double smoothing = 12;

        /// <summary>The longest time before a circle when the pull starts.</summary>
        private const double longest_ramp = 400;

        private OsuInputManager inputManager = null!;
        private bool movesCursor;

        private Vector2 offset;
        private Vector2? lastRaw;

        public void ApplyToDrawableRuleset(DrawableRuleset<OsuHitObject> drawableRuleset) => inputManager = ((UI.DrawableOsuRuleset)drawableRuleset).KeyBindingInputManager;

        public void ApplyToPlayer(Player player)
        {
            // positions in a replay already have the help in them.
            movesCursor = AssistType.Value != AimAssistType.Correction && inputManager.ReplayInputHandler == null;

            if (movesCursor)
                inputManager.CursorAssist = raw => raw + offsetOnScreen;
        }

        private Vector2 offsetOnScreen;

        public void Update(Playfield playfield)
        {
            if (AssistType.Value == AimAssistType.Correction)
            {
                extendHitAreas(playfield);
                return;
            }

            if (!movesCursor || inputManager.RawCursorPosition is not Vector2 rawOnScreen)
                return;

            Vector2 raw = playfield.ScreenSpaceToGamefield(rawOnScreen);
            Vector2 wanted = getWantedOffset(playfield, raw);
            double elapsed = Math.Abs(playfield.Clock.ElapsedFrameTime);

            if (AssistType.Value == AimAssistType.V3)
            {
                // the help is a part of the movement: no more than the hand itself moved, so it never drifts on its own.
                float allowed = Vector2.Distance(raw, lastRaw ?? raw) * (0.5f + 2.5f * Math.Max(Power.Value, SliderPower.Value));
                Vector2 step = wanted - offset;
                offset += step.Length <= allowed ? step : step.Normalized() * allowed;
            }
            else
            {
                offset = new Vector2(
                    (float)Interpolation.DampContinuously(offset.X, wanted.X, smoothing, elapsed),
                    (float)Interpolation.DampContinuously(offset.Y, wanted.Y, smoothing, elapsed));
            }

            lastRaw = raw;
            offsetOnScreen = playfield.GamefieldToScreenSpace(raw + offset) - rawOnScreen;
            inputManager.UpdateAssistedCursor();
        }

        private void extendHitAreas(Playfield playfield)
        {
            // up to a circle twice as large.
            var scale = new Vector2(1 + Power.Value);

            foreach (var drawable in playfield.HitObjectContainer.AliveObjects)
            {
                var circle = drawable as DrawableHitCircle ?? (drawable as DrawableSlider)?.HeadCircle;

                if (circle != null && circle.HitArea.Scale != scale)
                    circle.HitArea.Scale = scale;
            }
        }

        private Vector2 getWantedOffset(Playfield playfield, Vector2 raw)
        {
            double time = playfield.Clock.CurrentTime;

            DrawableOsuHitObject? target = null;
            double previousEnd = double.NegativeInfinity;
            Vector2? previousPosition = null;

            foreach (var drawable in playfield.HitObjectContainer.AliveObjects.OfType<DrawableOsuHitObject>().OrderBy(d => d.HitObject.StartTime))
            {
                switch (drawable)
                {
                    case DrawableSlider slider when slider.HeadCircle.Judged && time < slider.HitObject.EndTime && !slider.AllJudged:
                        return pull(raw, slider.Position + slider.Ball.DrawPosition, SliderPower.Value, sliderFov(slider));

                    case DrawableHitCircle { Judged: false }:
                    case DrawableSlider { HeadCircle.Judged: false }:
                        target = drawable;
                        break;

                    // nothing to aim at while a spinner is going.
                    case DrawableSpinner spinner when time >= spinner.HitObject.StartTime && time < spinner.HitObject.EndTime:
                        return Vector2.Zero;
                }

                if (target != null)
                    break;

                previousEnd = drawable.HitObject.GetEndTime();
                previousPosition = drawable.HitObject.StackedEndPosition;
            }

            if (target == null)
                return Vector2.Zero;

            double untilHit = target.HitObject.StartTime - time;
            double rampLength = Math.Clamp(target.HitObject.StartTime - previousEnd, 1, longest_ramp);
            float ramp = (float)Math.Clamp(1 - untilHit / rampLength, 0, 1);

            float jump = previousPosition is Vector2 previous ? Vector2.Distance(previous, target.HitObject.StackedPosition) : average_jump;
            return pull(raw, target.Position, Power.Value, circleFov(target.HitObject, jump)) * ramp;
        }

        private float circleFov(OsuHitObject hitObject, float jump) => AssistType.Value == AimAssistType.V1
            ? Math.Clamp(Fov.Value * jump / average_jump, Math.Min(MinFov.Value, MaxFov.Value), Math.Max(MinFov.Value, MaxFov.Value))
            : (float)hitObject.Radius * (1.5f + 3.5f * Power.Value);

        private float sliderFov(DrawableSlider slider) => (float)slider.HitObject.Radius * (1.5f + 3.5f * SliderPower.Value);

        private Vector2 pull(Vector2 from, Vector2 to, float power, float fov)
        {
            float distance = Vector2.Distance(from, to);

            if (distance >= fov)
                return Vector2.Zero;

            // nothing at the edge of the FOV, everything at the circle.
            float exponent = AssistType.Value == AimAssistType.V1 ? 2 * Acceleration.Value : 2;
            float strength = 1 - MathF.Pow(distance / fov, exponent);

            return (to - from) * power * strength;
        }
    }

    public enum AimAssistType
    {
        [Description("Aim Correction")]
        Correction,

        V1,
        V2,
        V3,
    }
}
