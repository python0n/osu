// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using osu.Framework.Allocation;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Sprites;
using osu.Game.Online.API;
using osu.Game.Online.Chat;

namespace osu.Game.Overlays.Toolbar
{
    /// <summary>
    /// TSG: opens the website of the server in the browser.
    /// </summary>
    public partial class ToolbarWebsiteButton : ToolbarButton
    {
        protected override Anchor TooltipAnchor => Anchor.TopRight;

        [BackgroundDependencyLoader]
        private void load(IAPIProvider api, OsuGame? game)
        {
            string url = api.Endpoints.WebsiteUrl;

            TooltipMain = "website";
            TooltipSub = new Uri(url).Host;
            SetIcon(FontAwesome.Solid.ExternalLinkAlt);

            Action = () => game?.OpenUrlExternally(url, LinkWarnMode.NeverWarn);
        }
    }
}
