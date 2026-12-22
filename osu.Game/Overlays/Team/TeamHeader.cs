// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using osu.Framework.Allocation;
using osu.Framework.Extensions.LocalisationExtensions;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Containers;
using osu.Framework.Graphics.Shapes;
using osu.Framework.Localisation;
using osu.Game.Graphics;
using osu.Game.Graphics.Sprites;
using osu.Game.Online.API.Requests.Responses;
using osu.Game.Overlays.Profile.Header.Components;
using osu.Game.Users.Drawables;
using osuTK;

namespace osu.Game.Overlays.Team
{
    /// <summary>
    /// Title of <see cref="TeamOverlay"/>, with the flag, name and numbers of the shown clan below.
    /// </summary>
    public partial class TeamHeader : OverlayHeader
    {
        private Container details = null!;

        protected override OverlayTitle CreateTitle() => new TeamHeaderTitle();

        protected override Drawable CreateContent() => details = new Container
        {
            RelativeSizeAxes = Axes.X,
            AutoSizeAxes = Axes.Y,
        };

        public void SetTeam(APITeam? team)
        {
            details.Clear();

            if (team != null)
                details.Add(new TeamDetails(team));
        }

        private partial class TeamDetails : CompositeDrawable
        {
            private readonly APITeam team;

            public TeamDetails(APITeam team)
            {
                this.team = team;
                RelativeSizeAxes = Axes.X;
                AutoSizeAxes = Axes.Y;
            }

            [BackgroundDependencyLoader]
            private void load(OverlayColourProvider colourProvider)
            {
                InternalChildren = new Drawable[]
                {
                    new Box { RelativeSizeAxes = Axes.Both, Colour = colourProvider.Background4 },
                    new FillFlowContainer
                    {
                        RelativeSizeAxes = Axes.X,
                        AutoSizeAxes = Axes.Y,
                        Direction = FillDirection.Vertical,
                        Spacing = new Vector2(20),
                        Padding = new MarginPadding { Horizontal = WaveOverlayContainer.HORIZONTAL_PADDING, Vertical = 25 },
                        Children = new Drawable[]
                        {
                            new FillFlowContainer
                            {
                                AutoSizeAxes = Axes.Both,
                                Direction = FillDirection.Horizontal,
                                Spacing = new Vector2(20),
                                Children = new Drawable[]
                                {
                                    new Container
                                    {
                                        Size = new Vector2(120, 60),
                                        Masking = true,
                                        CornerRadius = 8,
                                        Child = new DelayedLoadWrapper(new DrawableTeamFlag(team) { RelativeSizeAxes = Axes.Both }, 0) { RelativeSizeAxes = Axes.Both },
                                    },
                                    new FillFlowContainer
                                    {
                                        AutoSizeAxes = Axes.Both,
                                        Direction = FillDirection.Vertical,
                                        Anchor = Anchor.CentreLeft,
                                        Origin = Anchor.CentreLeft,
                                        Children = new Drawable[]
                                        {
                                            new OsuSpriteText { Text = team.Name, Font = OsuFont.GetFont(size: 28, weight: FontWeight.SemiBold) },
                                            new OsuSpriteText
                                            {
                                                Text = $"[{team.ShortName}], leader: {team.Leader.Username}, since {team.CreatedAt.ToLocalTime():d MMMM yyyy}",
                                                Font = OsuFont.GetFont(size: 14),
                                                Colour = colourProvider.Content2,
                                            },
                                        },
                                    },
                                },
                            },
                            new FillFlowContainer
                            {
                                AutoSizeAxes = Axes.Both,
                                Direction = FillDirection.Horizontal,
                                Spacing = new Vector2(40, 0),
                                Children = new Drawable[]
                                {
                                    number("Rank", team.Statistics.Rank is int rank ? $"#{rank:N0}" : "-"),
                                    number("Performance", $"{team.Statistics.Performance:N0}pp"),
                                    number("Ranked score", team.Statistics.RankedScore.ToLocalisableString(@"N0")),
                                    number("Play count", team.Statistics.PlayCount.ToLocalisableString(@"N0")),
                                    number("Members", team.Members.Length.ToLocalisableString(@"N0")),
                                },
                            },
                        },
                    },
                };
            }

            private static ProfileValueDisplay number(string title, LocalisableString value) => new ProfileValueDisplay(true)
            {
                Title = title,
                Content = { Text = value },
            };
        }

        private partial class TeamHeaderTitle : OverlayTitle
        {
            public TeamHeaderTitle()
            {
                Title = "clan";
                Description = "who plays together on TSG";
                Icon = OsuIcon.Team;
            }
        }
    }
}
