// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using osu.Framework.Allocation;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Containers;
using osu.Framework.Localisation;
using osu.Game.Graphics;
using osu.Game.Graphics.Sprites;
using osu.Game.Graphics.UserInterface;
using osu.Game.Localisation;
using osu.Game.Online.API.Requests.Responses;
using osu.Game.Overlays;

namespace osu.Game.Screens.Training
{
    /// <summary>
    /// One number of the player next to the one of the server. It counts up when shown.
    /// </summary>
    public partial class TrainingNumber : CompositeDrawable
    {
        private readonly APITrainingProfile.Number number;
        private Counter counter = null!;

        public TrainingNumber(APITrainingProfile.Number number)
        {
            this.number = number;
            RelativeSizeAxes = Axes.X;
            Width = 0.25f;
            AutoSizeAxes = Axes.Y;
        }

        [BackgroundDependencyLoader]
        private void load(OverlayColourProvider colours)
        {
            (string name, string unit, string description) = number.Key switch
            {
                @"short" => (@"Stopping short", @"%", @"How far before the centre the cursor stops on jumps. The radius is 100%."),
                @"spread" => (@"Spread", @"%", @"How widely your hits are spread. Less is a steadier hand."),
                @"miss" => (@"Misses on jumps", @"%", @"How many notes on jumps end as a miss."),
                @"ur" => (@"UR on jumps", string.Empty, @"How evenly you tap. Less is more even."),
                _ => (number.Key, string.Empty, string.Empty),
            };

            InternalChild = new FillFlowContainer
            {
                RelativeSizeAxes = Axes.X,
                AutoSizeAxes = Axes.Y,
                Direction = FillDirection.Vertical,
                Padding = new MarginPadding { Right = 16 },
                Children = new Drawable[]
                {
                    new OsuSpriteText { Text = TsgText.Of(name), Font = OsuFont.Default.With(size: 14), Colour = colours.Content2 },
                    counter = new Counter(unit),
                    new OsuSpriteText
                    {
                        Text = number.Server == null ? default : TsgText.Of(@"server: {0:0.#}{1}", number.Server.Value, unit),
                        Font = OsuFont.Default.With(size: 14, weight: FontWeight.SemiBold),
                        Colour = colours.Highlight1,
                    },
                    TrainingSection.CreateText(TsgText.Of(description), 13).With(t =>
                    {
                        t.Margin = new MarginPadding { Top = 4 };
                        t.Colour = colours.Content2;
                    }),
                }
            };
        }

        protected override void LoadComplete()
        {
            base.LoadComplete();
            counter.Current.Value = number.Value;
        }

        private partial class Counter : RollingCounter<double>
        {
            private readonly string unit;

            protected override double RollingDuration => 1100;
            protected override Easing RollingEasing => Easing.OutQuint;

            public Counter(string unit)
            {
                this.unit = unit;
            }

            protected override LocalisableString FormatCount(double count) => LocalisableString.Format(@"{0:0.#}{1}", count, unit);

            protected override OsuSpriteText CreateSpriteText() => new OsuSpriteText { Font = OsuFont.Default.With(size: 32, weight: FontWeight.Bold, fixedWidth: false) };
        }
    }
}
