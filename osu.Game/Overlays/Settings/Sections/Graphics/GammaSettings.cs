// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using osu.Framework.Allocation;
using osu.Framework.Graphics;
using osu.Framework.Localisation;
using osu.Game.Configuration;
using osu.Game.Graphics.UserInterfaceV2;

namespace osu.Game.Overlays.Settings.Sections.Graphics
{
    /// <summary>
    /// TSG: gamma of the game itself, the rest of the system stays as it is.
    /// </summary>
    public partial class GammaSettings : SettingsSubsection
    {
        protected override LocalisableString Header => "Gamma";

        [BackgroundDependencyLoader]
        private void load(OsuConfigManager config)
        {
            Children = new Drawable[]
            {
                new SettingsItemV2(new FormSliderBar<float>
                {
                    Caption = "Gamma",
                    HintText = "Above 1 dark places get brighter, below 1 they get darker. It changes only the game, not the whole screen.",
                    Current = config.GetBindable<float>(OsuSetting.Gamma),
                    KeyboardStep = 0.05f,
                    LabelFormat = v => $@"{v:0.00}",
                })
                {
                    Keywords = new[] { "brightness", "contrast", "dark", "jasnosc", "jasność" },
                },
                new SettingsItemV2(new FormCheckBox
                {
                    Caption = "Gamma only during gameplay",
                    HintText = "Menus keep their normal colours.",
                    Current = config.GetBindable<bool>(OsuSetting.GammaOnlyInGameplay),
                }),
            };
        }
    }
}
