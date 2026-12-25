// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System.Collections.Generic;
using System.Linq;
using osu.Framework.Allocation;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Containers;
using osu.Framework.Graphics.Shapes;
using osu.Framework.Localisation;
using osu.Game.Graphics;
using osu.Game.Graphics.Sprites;
using osu.Game.Localisation;
using osu.Game.Online.API.Requests.Responses;
using osu.Game.Overlays;

namespace osu.Game.Screens.Training
{
    /// <summary>
    /// The history of the aim as a table. A longer bar is a cursor which stops farther from the circle.
    /// </summary>
    public partial class TrainingPeriods : CompositeDrawable
    {
        private readonly IReadOnlyList<APITrainingProfile.Period> periods;

        public TrainingPeriods(IReadOnlyList<APITrainingProfile.Period> periods)
        {
            this.periods = periods;
            RelativeSizeAxes = Axes.X;
            AutoSizeAxes = Axes.Y;
        }

        [Resolved]
        private OverlayColourProvider colours { get; set; } = null!;

        [Resolved]
        private OsuColour osuColours { get; set; } = null!;

        [BackgroundDependencyLoader]
        private void load()
        {
            var flow = TrainingSection.CreateFlow(4);
            InternalChild = flow;

            flow.Add(createRow(false, header(@"Period"), header(@"Stopping short"), header(@"Spread"), header(@"Misses"), header(@"Playcount a month")));

            double worst = periods.Max(p => p.Short), best = periods.Min(p => p.Short);

            for (int i = 0; i < periods.Count; i++)
            {
                var period = periods[i];
                flow.Add(createRow(true,
                    cell($@"{Month(period.From)} - {Month(period.To)}", FontWeight.SemiBold),
                    createShort(period.Short, worst, period.Short == best, i),
                    cell(percent(period.Spread)),
                    cell(percent(period.Miss)),
                    cell(LocalisableString.Format(@"{0:N0}", period.Tries))));
            }
        }

        /// <summary>07.2024 from 2024-07.</summary>
        public static string Month(string month) => month.Length == 7 ? $@"{month[5..]}.{month[..4]}" : month;

        private static LocalisableString percent(double value) => LocalisableString.Format(@"{0:0.#}%", value);

        private Drawable header(string text) => new OsuSpriteText { Text = TsgText.Of(text), Font = OsuFont.Default.With(size: 13), Colour = colours.Content2, Anchor = Anchor.CentreLeft, Origin = Anchor.CentreLeft };

        private static Drawable cell(LocalisableString text, FontWeight weight = FontWeight.Regular) =>
            new OsuSpriteText { Text = text, Font = OsuFont.Default.With(size: 16, weight: weight), Anchor = Anchor.CentreLeft, Origin = Anchor.CentreLeft };

        private Drawable createShort(double value, double worst, bool best, int index)
        {
            Box bar;
            var container = new Container
            {
                RelativeSizeAxes = Axes.Both,
                Children = new Drawable[]
                {
                    new Container
                    {
                        RelativeSizeAxes = Axes.X,
                        Height = 10,
                        Padding = new MarginPadding { Left = 60, Right = 24 },
                        Anchor = Anchor.CentreLeft,
                        Origin = Anchor.CentreLeft,
                        Child = new Container
                        {
                            RelativeSizeAxes = Axes.Both,
                            Masking = true,
                            CornerRadius = 3,
                            Child = bar = new Box { RelativeSizeAxes = Axes.Both, Width = 0, Colour = best ? osuColours.Lime1 : colours.Highlight1 },
                        }
                    },
                    cell(percent(value), FontWeight.Bold),
                }
            };
            bar.OnLoadComplete += _ => bar.Delay(300 + index * 90).ResizeWidthTo(worst > 0 ? (float)System.Math.Max(0.02, value / worst) : 0, 900, Easing.OutQuint);
            return container;
        }

        private Drawable createRow(bool background, params Drawable[] cells) => new Container
        {
            RelativeSizeAxes = Axes.X,
            Height = background ? 32 : 20,
            Masking = true,
            CornerRadius = 5,
            Children = new Drawable[]
            {
                new Box { RelativeSizeAxes = Axes.Both, Colour = colours.Background3, Alpha = background ? 1 : 0 },
                new GridContainer
                {
                    RelativeSizeAxes = Axes.Both,
                    Padding = new MarginPadding { Horizontal = 12 },
                    ColumnDimensions = new[]
                    {
                        new Dimension(GridSizeMode.Absolute, 190),
                        new Dimension(),
                        new Dimension(GridSizeMode.Absolute, 95),
                        new Dimension(GridSizeMode.Absolute, 85),
                        new Dimension(GridSizeMode.Absolute, 115),
                    },
                    Content = new[] { cells },
                },
            }
        };
    }
}
