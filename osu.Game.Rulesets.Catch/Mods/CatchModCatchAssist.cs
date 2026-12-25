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
using osu.Game.Rulesets.Catch.Objects;
using osu.Game.Rulesets.Catch.UI;
using osu.Game.Rulesets.Mods;
using osu.Game.Rulesets.UI;
using osu.Game.Screens.Play;

namespace osu.Game.Rulesets.Catch.Mods
{
    /// <summary>
    /// Helps with the position of the catcher. The helped position is the real one: it is in the replay and decides what is caught.
    /// </summary>
    public class CatchModCatchAssist : Mod, ICheatMod, IApplicableToDrawableRuleset<CatchHitObject>, IApplicableToPlayer
    {
        public override string Name => "Catch Assist";
        public override string Acronym => "CAS";
        public override IconUsage? Icon => OsuIcon.ModTsgCatchAssist;
        public override ModType Type => ModType.Cheats;
        public override LocalisableString Description => "The plate knows the way.";
        public override bool Ranked => true; // in rankings of its own
        public override bool ValidForMultiplayer => false;
        public override bool ValidForMultiplayerAsFreeMod => false;
        public override Type[] IncompatibleMods => new[] { typeof(ModRelax), typeof(ModAutoplay) };

        [SettingSource("Type", "Brake: stops you from running past the next fruit. Magnet: pulls you to it. Wide plate: also catches fruit next to the plate.", 0)]
        public Bindable<CatchAssistType> AssistType { get; } = new Bindable<CatchAssistType>(CatchAssistType.Magnet);

        [SettingSource("Power", "How strong the help is.", 1)]
        public BindableFloat Power { get; } = new BindableFloat(0.5f) { MinValue = 0, MaxValue = 1, Precision = 0.01f };

        public override IEnumerable<(LocalisableString setting, LocalisableString value)> SettingDescription
        {
            get
            {
                yield return ("Type", AssistType.Value.GetDescription());
                yield return ("Power", $"{Power.Value:P0}");
            }
        }

        /// <summary>How long before its time a fruit starts to matter, in real time.</summary>
        private const double longest_ahead = 600;

        /// <summary>How far next to the plate the strongest magnet reaches, in osu! pixels.</summary>
        private const float magnet_reach = 160;

        private CatchPlayfield playfield = null!;
        private CatchInputManager inputManager = null!;

        public void ApplyToDrawableRuleset(DrawableRuleset<CatchHitObject> drawableRuleset)
        {
            playfield = (CatchPlayfield)drawableRuleset.Playfield;
            inputManager = ((DrawableCatchRuleset)drawableRuleset).KeyBindingInputManager;
        }

        public void ApplyToPlayer(Player player)
        {
            // positions in a replay already have the help in them.
            if (inputManager.ReplayInputHandler == null)
                playfield.CatcherArea.MovementAssist = assist;
        }

        private float assist(float from, float to)
        {
            // the way of a hyperdash is right already.
            if (Power.Value == 0 || (playfield.Catcher.HyperDashing && AssistType.Value != CatchAssistType.WidePlate))
                return to;

            double time = playfield.Time.Current;
            float plate = playfield.Catcher.CatchWidth / 2;

            switch (AssistType.Value)
            {
                case CatchAssistType.Brake:
                {
                    if (from == to || nextTarget(time) is not PalpableCatchHitObject target)
                        return to;

                    // with the full power the catcher stops right under the fruit, with less of it closer to where it would still be caught.
                    float allowance = plate * (0.9f - 0.9f * Power.Value);
                    float limit = target.EffectiveX + Math.Sign(to - from) * allowance;

                    // only when it was not passed already.
                    if (to > from)
                        return from <= limit ? Math.Min(to, limit) : to;

                    return from >= limit ? Math.Max(to, limit) : to;
                }

                case CatchAssistType.Magnet:
                {
                    if (nextTarget(time) is not PalpableCatchHitObject target)
                        return to;

                    float distance = target.EffectiveX - to;
                    float missing = Math.Abs(distance) - plate * 0.5f;

                    if (missing <= 0 || missing > plate * 0.5f + magnet_reach * Power.Value)
                        return to;

                    float pull = (float)(Power.Value * Catcher.BASE_DASH_SPEED * Math.Abs(playfield.Clock.ElapsedFrameTime));
                    return to + Math.Sign(distance) * Math.Min(pull, missing);
                }

                case CatchAssistType.WidePlate:
                {
                    foreach (var target in playfield.GetTargets().TakeWhile(t => t.StartTime <= time))
                    {
                        float distance = target.EffectiveX - to;

                        if (Math.Abs(distance) > plate && Math.Abs(distance) <= plate * (1 + Power.Value))
                            to = target.EffectiveX - Math.Sign(distance) * plate * 0.98f;
                    }

                    return to;
                }

                default:
                    return to;
            }
        }

        private PalpableCatchHitObject? nextTarget(double time)
        {
            var target = playfield.GetTargets().FirstOrDefault();
            return target == null || target.StartTime - time > longest_ahead * playfield.Clock.Rate ? null : target;
        }
    }

    public enum CatchAssistType
    {
        Brake,
        Magnet,

        [Description("Wide plate")]
        WidePlate,
    }
}
