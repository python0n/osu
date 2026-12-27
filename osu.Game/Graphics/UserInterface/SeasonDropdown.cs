// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using System.Collections.Generic;
using System.Linq;
using osu.Framework.Localisation;
using osu.Game.Localisation;
using osu.Game.Online.API.Requests.Responses;

namespace osu.Game.Graphics.UserInterface
{
    /// <summary>
    /// Switches between seasons of TSG!cheat or TSG!tilt.
    /// </summary>
    public partial class SeasonDropdown : OsuDropdown<APISeason>
    {
        /// <param name="seasons">All of them, the newest first.</param>
        /// <param name="chosen">The number of the one which is shown now.</param>
        /// <param name="changed">Called with the number of another one.</param>
        public SeasonDropdown(IReadOnlyList<APISeason> seasons, int? chosen, Action<int> changed)
        {
            Width = 340;
            Items = seasons;

            if (seasons.FirstOrDefault(s => s.Number == chosen) is APISeason season)
                Current.Value = season;

            Current.ValueChanged += s => changed(s.NewValue.Number);
        }

        protected override LocalisableString GenerateItemText(APISeason item) => item.Now
            ? TsgText.Of(@"Season {0}, until {1:d MMMM yyyy}", item.Number, item.LastDay)
            : TsgText.Of(@"Season {0}, {1:d.MM.yyyy} - {2:d.MM.yyyy}", item.Number, item.StartsAt.ToLocalTime(), item.LastDay);
    }
}
