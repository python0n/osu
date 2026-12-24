// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using System.Collections.Generic;
using System.Linq;
using osu.Framework.Allocation;
using osu.Framework.Bindables;
using osu.Framework.Extensions.LocalisationExtensions;
using osu.Game.Graphics;
using osu.Game.Graphics.Sprites;
using osu.Game.Online.API.Requests.Responses;

namespace osu.Game.Overlays.Profile.Header.Components
{
    /// <summary>
    /// The total pp of a player on each day of the last year.
    /// </summary>
    public partial class PerformanceGraph : UserGraph<DateTime, int>
    {
        // not the user, two profiles of the same player in different modes count as equal.
        public readonly Bindable<APIPerformanceHistory?> History = new Bindable<APIPerformanceHistory?>();

        [BackgroundDependencyLoader]
        private void load(OverlayColourProvider colourProvider)
        {
            // the graph above is the rank and looks the same.
            Add(new OsuSpriteText
            {
                Text = "pp",
                Font = OsuFont.GetFont(size: 12),
                Colour = colourProvider.Content2,
            });
        }

        protected override void LoadComplete()
        {
            base.LoadComplete();

            History.BindValueChanged(e =>
            {
                var history = e.NewValue;

                // a single day is no graph yet.
                bool hasData = history?.Start != null && history.Values?.Length > 1;

                Data = hasData ? history!.Values!.Select((pp, day) => new KeyValuePair<DateTime, int>(history.Start!.Value.AddDays(day), pp)).ToArray() : null;
                Alpha = hasData ? 1 : 0;
            }, true);
        }

        protected override float GetDataPointHeight(int pp) => pp;

        protected override UserGraphTooltipContent GetTooltipContent(DateTime day, int pp) => new UserGraphTooltipContent
        {
            Name = "pp",
            Count = pp.ToLocalisableString("#,##0"),
            Time = day.ToLocalisableString("d MMMM yyyy"),
        };
    }
}
