// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using System.Collections.Generic;
using osu.Framework.Audio;
using osu.Framework.Bindables;
using osu.Framework.Graphics.Sprites;
using osu.Framework.Localisation;
using osu.Game.Configuration;
using osu.Game.Overlays.Settings;

namespace osu.Game.Rulesets.Mods
{
    /// <summary>
    /// Changes the speed of a map. Unlike <see cref="ModRateAdjust"/>, it adds up with Double Time or Half Time.
    /// </summary>
    public abstract class ModTimewarp : Mod, ICheatMod, IApplicableToRate
    {
        public override string Name => "Timewarp";
        public override string Acronym => "TW";
        public override IconUsage? Icon => FontAwesome.Solid.History;
        public override ModType Type => ModType.Cheats;
        public override LocalisableString Description => "Any speed, pp counts for real speed.";
        public override bool ValidForMultiplayer => false;
        public override bool ValidForMultiplayerAsFreeMod => false;
        public override Type[] IncompatibleMods => new[] { typeof(ModAutoplay), typeof(ModTimeRamp), typeof(ModAdaptiveSpeed) };

        [SettingSource("Rate", "How fast the map goes.", 0, SettingControlType = typeof(MultiplierSettingsSlider))]
        public BindableNumber<double> SpeedChange { get; } = new BindableDouble(0.9)
        {
            MinValue = 0.5,
            MaxValue = 2,
            Precision = 0.01,
        };

        [SettingSource("Force pitch shift", "The pitch changes together with the speed.", 1)]
        public BindableBool AdjustPitch { get; } = new BindableBool();

        private readonly RateAdjustModHelper rateAdjustHelper;

        protected ModTimewarp()
        {
            rateAdjustHelper = new RateAdjustModHelper(SpeedChange);
            rateAdjustHelper.HandleAudioAdjustments(AdjustPitch);
        }

        public double ApplyToRate(double time, double rate) => rate * SpeedChange.Value;

        public void ApplyToTrack(IAdjustableAudioComponent track) => rateAdjustHelper.ApplyToTrack(track);

        public void ApplyToSample(IAdjustableAudioComponent sample)
        {
            if (AdjustPitch.Value)
                sample.AddAdjustment(AdjustableProperty.Frequency, SpeedChange);
        }

        public override string ExtendedIconInformation => FormattableString.Invariant($"{SpeedChange.Value:N2}x");

        public override IEnumerable<(LocalisableString setting, LocalisableString value)> SettingDescription
        {
            get
            {
                yield return ("Rate", FormattableString.Invariant($"{SpeedChange.Value:N2}x"));

                if (AdjustPitch.Value)
                    yield return ("Force pitch shift", "On");
            }
        }
    }
}
