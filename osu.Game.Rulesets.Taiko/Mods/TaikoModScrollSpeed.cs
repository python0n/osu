// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using System.Collections.Generic;
using osu.Framework.Bindables;
using osu.Framework.Graphics.Sprites;
using osu.Framework.Localisation;
using osu.Game.Configuration;
using osu.Game.Graphics;
using osu.Game.Overlays.Settings;
using osu.Game.Rulesets.Mods;
using osu.Game.Rulesets.Taiko.Objects;
using osu.Game.Rulesets.Taiko.UI;
using osu.Game.Rulesets.UI;
using osu.Game.Utils;

namespace osu.Game.Rulesets.Taiko.Mods
{
    /// <summary>
    /// Taiko has no approach rate: how much time there is to read a note depends on how fast it scrolls.
    /// </summary>
    public class TaikoModScrollSpeed : Mod, ICheatMod, IApplicableToDrawableRuleset<TaikoHitObject>
    {
        public override string Name => "Scroll Speed Changer";
        public override string Acronym => "SSC";
        public override IconUsage? Icon => OsuIcon.ModTsgApproachRateChanger;
        public override ModType Type => ModType.Cheats;
        public override LocalisableString Description => "Too fast to read?";
        public override bool Ranked => true; // in rankings of its own
        public override bool ValidForMultiplayer => false;
        public override bool ValidForMultiplayerAsFreeMod => false;
        public override Type[] IncompatibleMods => new[] { typeof(ModAutoplay), typeof(TaikoModConstantSpeed) };

        [SettingSource("Scroll speed", "How fast the notes move, compared to the map.", 0, SettingControlType = typeof(MultiplierSettingsSlider))]
        public BindableNumber<double> ScrollSpeed { get; } = new BindableDouble(1)
        {
            MinValue = 0.3,
            MaxValue = 3,
            Precision = 0.05,
        };

        [SettingSource("Same at any speed", "Double Time, Half Time and Timewarp do not change how fast the notes move.", 1)]
        public BindableBool KeepWithSpeed { get; } = new BindableBool(true);

        [SettingSource("No speed changes", "All notes move at the same speed, also when the map changes it.", 2)]
        public BindableBool Constant { get; } = new BindableBool();

        public override string ExtendedIconInformation => FormattableString.Invariant($"{ScrollSpeed.Value:0.##}x");

        public override IEnumerable<(LocalisableString setting, LocalisableString value)> SettingDescription
        {
            get
            {
                yield return ("Scroll speed", FormattableString.Invariant($"{ScrollSpeed.Value:0.##}x"));

                if (!KeepWithSpeed.Value)
                    yield return ("Same at any speed", "Off");

                if (Constant.Value)
                    yield return ("No speed changes", "On");
            }
        }

        public void ApplyToDrawableRuleset(DrawableRuleset<TaikoHitObject> drawableRuleset)
        {
            var taikoRuleset = (DrawableTaikoRuleset)drawableRuleset;
            double rate = KeepWithSpeed.Value ? ModUtils.CalculateRateWithMods(drawableRuleset.Mods) : 1;

            taikoRuleset.ScrollSpeed = ScrollSpeed.Value / rate;

            if (Constant.Value)
                taikoRuleset.VisualisationMethod = ScrollVisualisationMethod.Constant;
        }
    }
}
