// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System.Collections.Generic;
using System.Linq;
using osu.Framework.Allocation;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Containers;
using osu.Framework.Localisation;
using osu.Game.Graphics;
using osu.Game.Graphics.Sprites;
using osu.Game.Graphics.UserInterface;
using osu.Game.Localisation;
using osu.Game.Online.API;
using osu.Game.Online.API.Requests;
using osu.Game.Online.API.Requests.Responses;
using osu.Game.Overlays;
using osu.Game.Screens.Training;
using osuTK;

namespace osu.Game.Screens.Tilt
{
    /// <summary>
    /// Players by their nerves, in this season or in one of the past ones.
    /// </summary>
    public partial class TiltRanking : FillFlowContainer
    {
        [Resolved]
        private IAPIProvider api { get; set; } = null!;

        [Resolved]
        private OverlayColourProvider colours { get; set; } = null!;

        private GetTiltRankingRequest? request;

        public TiltRanking()
        {
            RelativeSizeAxes = Axes.X;
            AutoSizeAxes = Axes.Y;
            Direction = FillDirection.Vertical;
            Spacing = new Vector2(8);
        }

        /// <param name="season">The one which is on now when it is left out.</param>
        public void ShowSeason(int? season = null)
        {
            request?.Cancel();

            var asked = request = new GetTiltRankingRequest(season);
            asked.Success += r => Schedule(() => show(r));
            asked.Failure += _ => Schedule(() =>
            {
                if (request == asked && Count == 0) Child = TrainingSection.CreateText(TsgText.Of(@"TSG did not answer. Come back here in a moment."));
            });
            api.Queue(asked);
        }

        private void show(APITiltRanking ranking)
        {
            var rows = new List<Drawable>();

            if (ranking.Seasons.Count > 0)
                rows.Add(new SeasonDropdown(ranking.Seasons, ranking.Season, number => ShowSeason(number)));

            if (ranking.Ranking.Count == 0)
                rows.Add(TrainingSection.CreateText(TsgText.Of(@"Nobody is here yet. Be the first one.")));

            int place = 0;
            int last = int.MaxValue;

            foreach ((int i, var entry) in ranking.Ranking.Select((e, i) => (i, e)))
            {
                if (entry.Nerves < last) place = i + 1;
                last = entry.Nerves;
                rows.Add(createRow(place, entry));
            }

            Children = rows;
        }

        private Drawable createRow(int place, APITiltRanking.Entry entry)
        {
            bool mine = entry.User.Id == api.LocalUser.Value.Id;

            return new Container
            {
                RelativeSizeAxes = Axes.X,
                Height = 24,
                Children = new Drawable[]
                {
                    text($@"#{place}", 0, FontWeight.Bold),
                    text(entry.User.Username, 60, FontWeight.Bold),
                    text(TiltInfo.NervesTitle(entry.Nerves), 270, FontWeight.Regular),
                    text(TsgText.Of(@"nerves: {0}", entry.Nerves), 450, FontWeight.SemiBold),
                    text(TsgText.Of(@"won {0}, lost {1}", entry.Won, entry.Lost), 580, FontWeight.Regular),
                }
            };

            OsuSpriteText text(LocalisableString what, float x, FontWeight weight) => new OsuSpriteText
            {
                X = x,
                Anchor = Anchor.CentreLeft,
                Origin = Anchor.CentreLeft,
                Text = what,
                Font = OsuFont.Default.With(size: 16, weight: weight),
                Colour = mine ? colours.Highlight1 : colours.Content1,
            };
        }

        protected override void Dispose(bool isDisposing)
        {
            request?.Cancel();
            base.Dispose(isDisposing);
        }
    }
}
