// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using osu.Framework.Bindables;
using osu.Framework.Graphics.Sprites;
using osu.Game.Configuration;
using osu.Game.Graphics;
using osu.Game.Screens.Play;

namespace osu.Game.Rulesets.Mods
{
    public abstract class ModRelax : Mod, IApplicableFailOverride, IApplicableToHUD, IReadFromConfig
    {
        public override string Name => "Relax";
        public override string Acronym => "RX";
        public override IconUsage? Icon => OsuIcon.ModRelax;
        public override ModType Type => ModType.Automation;
        public override bool Ranked => true; // TSG: in rankings of its own
        public override Type[] IncompatibleMods => new[] { typeof(ModAutoplay) };

        /// <summary>
        /// TSG: Relax can't be failed in stable, here it is a choice.
        /// </summary>
        [SettingSource("Allow failing", "Whether the play ends when health runs out. Without it you can't fail, like in osu! stable.")]
        public BindableBool AllowFailing { get; } = new BindableBool();

        private readonly Bindable<bool> showHealthBar = new Bindable<bool>(true);

        public bool PerformFail() => AllowFailing.Value;

        public bool RestartOnFail => false;

        public void ReadFromConfig(OsuConfigManager config)
        {
            if (!AllowFailing.Value)
                config.BindWith(OsuSetting.ShowHealthDisplayWhenCantFail, showHealthBar);
        }

        public void ApplyToHUD(HUDOverlay overlay)
        {
            if (!AllowFailing.Value)
                overlay.ShowHealthBar.BindTo(showHealthBar);
        }
    }
}
