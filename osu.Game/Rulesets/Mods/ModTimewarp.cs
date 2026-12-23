// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using System.Collections.Generic;
using System.Linq;
using osu.Framework.Audio;
using osu.Framework.Bindables;
using osu.Framework.Graphics.Sprites;
using osu.Framework.Localisation;
using osu.Game.Configuration;
using osu.Game.Graphics;
using osu.Game.Overlays.Settings;

namespace osu.Game.Rulesets.Mods
{
    /// <summary>
    /// Sets the speed at which a map is played, no matter which speed it would have because of Double Time or Half Time:
    /// Nightcore together with a rate of 1.0x is played at the normal speed. Star rating and pp stay those of Nightcore.
    /// </summary>
    public abstract class ModTimewarp : Mod, ICheatMod, IApplicableToRate
    {
        public override string Name => "Timewarp";
        public override string Acronym => "TW";
        public override IconUsage? Icon => OsuIcon.ModTsgTimewarp;
        public override ModType Type => ModType.Cheats;
        public override LocalisableString Description => "Your own speed, pp stays the same.";
        public override bool Ranked => true; // in rankings of its own
        public override bool ValidForMultiplayer => false;
        public override bool ValidForMultiplayerAsFreeMod => false;
        public override Type[] IncompatibleMods => new[] { typeof(ModAutoplay), typeof(ModTimeRamp), typeof(ModAdaptiveSpeed) };

        [SettingSource("Rate", "The speed you play at. Double Time, Nightcore and Half Time do not change it.", 0, SettingControlType = typeof(MultiplierSettingsSlider))]
        public BindableNumber<double> SpeedChange { get; } = new BindableDouble(1)
        {
            MinValue = 0.5,
            MaxValue = 2,
            Precision = 0.01,
        };

        [SettingSource("Force pitch shift", "The pitch changes together with the speed.", 1)]
        public BindableBool AdjustPitch { get; } = new BindableBool();

        /// <summary>What has to be changed on top of the other mod, for a track which already has its speed.</summary>
        private readonly BindableNumber<double> relativeSpeed = new BindableDouble(1);

        private IBindable<double>? speedOfOtherMod;

        private readonly RateAdjustModHelper rateAdjustHelper;

        protected ModTimewarp()
        {
            rateAdjustHelper = new RateAdjustModHelper(relativeSpeed);
            rateAdjustHelper.HandleAudioAdjustments(AdjustPitch);
            SpeedChange.BindValueChanged(_ => updateRelativeSpeed(), true);
        }

        private void updateRelativeSpeed() => relativeSpeed.Value = SpeedChange.Value / (speedOfOtherMod?.Value ?? 1);

        /// <summary>
        /// Tells this mod what else is selected. Has to be called before <see cref="ApplyToTrack"/>.
        /// </summary>
        public void AdjustTo(IEnumerable<Mod> mods)
        {
            speedOfOtherMod?.UnbindAll();
            speedOfOtherMod = mods.OfType<ModRateAdjust>().FirstOrDefault()?.SpeedChange.GetBoundCopy();
            speedOfOtherMod?.BindValueChanged(_ => updateRelativeSpeed());
            updateRelativeSpeed();
        }

        // always the last one to be asked, see ModUtils.CalculateRateWithMods().
        public double ApplyToRate(double time, double rate) => SpeedChange.Value;

        public void ApplyToTrack(IAdjustableAudioComponent track) => rateAdjustHelper.ApplyToTrack(track);

        public void ApplyToSample(IAdjustableAudioComponent sample)
        {
            if (AdjustPitch.Value)
                sample.AddAdjustment(AdjustableProperty.Frequency, relativeSpeed);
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
