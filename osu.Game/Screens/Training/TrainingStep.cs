// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using osu.Framework.Allocation;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Containers;
using osu.Framework.Graphics.Shapes;
using osu.Framework.Localisation;
using osu.Game.Graphics;
using osu.Game.Graphics.Sprites;
using osu.Game.Overlays;
using osuTK;

namespace osu.Game.Screens.Training
{
    /// <summary>
    /// A numbered step with its controls below.
    /// </summary>
    public partial class TrainingStep : CompositeDrawable
    {
        private const float indent = 44;

        private readonly int number;
        private readonly LocalisableString title;
        private readonly LocalisableString description;
        private readonly Drawable? controls;

        public TrainingStep(int number, LocalisableString title, LocalisableString description, Drawable? controls = null)
        {
            this.number = number;
            this.title = title;
            this.description = description;
            this.controls = controls;
            RelativeSizeAxes = Axes.X;
            AutoSizeAxes = Axes.Y;
        }

        [BackgroundDependencyLoader]
        private void load(OverlayColourProvider colours)
        {
            var flow = new FillFlowContainer
            {
                RelativeSizeAxes = Axes.X,
                AutoSizeAxes = Axes.Y,
                Direction = FillDirection.Vertical,
                Padding = new MarginPadding { Left = indent, Top = 5 },
                Spacing = new Vector2(2),
                Children = new Drawable[]
                {
                    new OsuSpriteText { Text = title, Font = OsuFont.Default.With(size: 17, weight: FontWeight.Bold) },
                    TrainingSection.CreateText(description, 15).With(t => t.Colour = colours.Content2),
                }
            };

            if (controls != null)
            {
                controls.Margin = new MarginPadding { Top = 10 };
                flow.Add(controls);
            }

            InternalChildren = new Drawable[]
            {
                new CircularContainer
                {
                    Size = new Vector2(30),
                    Masking = true,
                    Children = new Drawable[]
                    {
                        new Box { RelativeSizeAxes = Axes.Both, Colour = colours.Background2 },
                        new OsuSpriteText { Text = number.ToString(), Font = OsuFont.Default.With(size: 17, weight: FontWeight.Bold), Anchor = Anchor.Centre, Origin = Anchor.Centre },
                    }
                },
                flow,
            };
        }
    }
}
