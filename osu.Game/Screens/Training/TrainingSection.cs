// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System.Collections.Generic;
using osu.Framework.Allocation;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Containers;
using osu.Framework.Graphics.Shapes;
using osu.Framework.Localisation;
using osu.Game.Graphics;
using osu.Game.Graphics.Containers;
using osu.Game.Graphics.Sprites;
using osu.Game.Overlays;
using osuTK;

namespace osu.Game.Screens.Training
{
    /// <summary>
    /// A titled panel of the training center.
    /// </summary>
    public partial class TrainingSection : CompositeDrawable
    {
        public Drawable Child
        {
            set => content.Child = value;
        }

        public IReadOnlyList<Drawable> Children
        {
            set => content.Children = value;
        }

        private readonly FillFlowContainer content;
        private readonly LocalisableString title;

        public TrainingSection(LocalisableString title)
        {
            this.title = title;
            content = CreateFlow(12);
            Anchor = Anchor.TopCentre;
            Origin = Anchor.TopCentre;
            RelativeSizeAxes = Axes.X;
            AutoSizeAxes = Axes.Y;
            Masking = true;
            CornerRadius = 10;
        }

        [BackgroundDependencyLoader]
        private void load(OverlayColourProvider colours)
        {
            InternalChildren = new Drawable[]
            {
                new Box { RelativeSizeAxes = Axes.Both, Colour = colours.Background4 },
                new FillFlowContainer
                {
                    RelativeSizeAxes = Axes.X,
                    AutoSizeAxes = Axes.Y,
                    Direction = FillDirection.Vertical,
                    Spacing = new Vector2(10),
                    Padding = new MarginPadding(20),
                    Children = new Drawable[]
                    {
                        new OsuSpriteText { Text = title, Font = OsuFont.TorusAlternate.With(size: 20, weight: FontWeight.SemiBold), Colour = colours.Highlight1 },
                        content,
                    }
                }
            };
        }

        public static FillFlowContainer CreateFlow(float spacing) => new FillFlowContainer
        {
            RelativeSizeAxes = Axes.X,
            AutoSizeAxes = Axes.Y,
            Direction = FillDirection.Vertical,
            Spacing = new Vector2(spacing),
        };

        public static OsuTextFlowContainer CreateText(LocalisableString text, float size = 16) => new OsuTextFlowContainer(t => t.Font = OsuFont.Default.With(size: size))
        {
            RelativeSizeAxes = Axes.X,
            AutoSizeAxes = Axes.Y,
            Text = text,
        };
    }
}
