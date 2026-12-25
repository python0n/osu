// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using osu.Framework.Allocation;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Containers;
using osu.Framework.Graphics.Shapes;
using osu.Framework.Graphics.Sprites;
using osu.Framework.Input.Events;
using osu.Game.Overlays;
using osuTK;

namespace osu.Game.Screens.Training
{
    /// <summary>
    /// The dumbbell of the training center. It is lifted twice when the screen opens and once when hovered.
    /// </summary>
    public partial class TrainingIcon : CompositeDrawable
    {
        private const double lift_duration = 380;

        private SpriteIcon icon = null!;
        private CircularContainer ripple = null!;

        [BackgroundDependencyLoader]
        private void load(OverlayColourProvider colours)
        {
            Size = new Vector2(64);

            InternalChildren = new Drawable[]
            {
                ripple = new CircularContainer
                {
                    RelativeSizeAxes = Axes.Both,
                    Anchor = Anchor.Centre,
                    Origin = Anchor.Centre,
                    Masking = true,
                    BorderThickness = 5,
                    BorderColour = colours.Highlight1,
                    Alpha = 0,
                    Child = new Box { RelativeSizeAxes = Axes.Both, Alpha = 0, AlwaysPresent = true },
                },
                new CircularContainer
                {
                    RelativeSizeAxes = Axes.Both,
                    Masking = true,
                    Children = new Drawable[]
                    {
                        new Box { RelativeSizeAxes = Axes.Both, Colour = colours.Colour4 },
                        icon = new SpriteIcon { Icon = TrainingScreen.ICON, Size = new Vector2(32), Anchor = Anchor.Centre, Origin = Anchor.Centre },
                    }
                },
            };
        }

        public void Appear()
        {
            this.ScaleTo(0).Then().ScaleTo(1, 900, Easing.OutElasticHalf);
            icon.RotateTo(-50).RotateTo(0, 600, Easing.OutBack);

            using (BeginDelayedSequence(650))
            {
                lift();
                using (BeginDelayedSequence(lift_duration * 2 + 60))
                    lift();
            }
        }

        private void lift()
        {
            icon.MoveToY(-9, lift_duration, Easing.OutCubic).Then().MoveToY(0, lift_duration, Easing.InCubic);
            icon.RotateTo(-9, lift_duration, Easing.OutCubic).Then().RotateTo(0, lift_duration, Easing.InCubic);

            using (BeginDelayedSequence(lift_duration * 2))
                ripple.ScaleTo(1).FadeTo(0.7f).ScaleTo(1.5f, 500, Easing.OutQuint).FadeOut(500, Easing.OutQuint);
        }

        protected override bool OnHover(HoverEvent e)
        {
            icon.FinishTransforms();
            lift();
            return base.OnHover(e);
        }
    }
}
