// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using osu.Framework.Allocation;
using osu.Framework.Extensions.Color4Extensions;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Colour;
using osu.Framework.Graphics.Containers;
using osu.Framework.Graphics.Shapes;
using osuTK.Graphics;

namespace osu.Game.Screens.Tilt
{
    /// <summary>
    /// The edges of the screen, swimming more and more as the player gets closer to the limit.
    /// It is only at the table, never while a map is played.
    /// </summary>
    public partial class TiltEdges : CompositeDrawable
    {
        public float Fill;

        private Box left = null!;
        private Box right = null!;
        private Box top = null!;
        private Box bottom = null!;

        [BackgroundDependencyLoader]
        private void load()
        {
            RelativeSizeAxes = Axes.Both;

            Color4 colour = Color4Extensions.FromHex(@"ff2f6d");
            Color4 none = colour.Opacity(0);

            InternalChildren = new Drawable[]
            {
                left = new Box { RelativeSizeAxes = Axes.Both, Width = 0, Colour = ColourInfo.GradientHorizontal(colour, none) },
                right = new Box { RelativeSizeAxes = Axes.Both, Width = 0, Anchor = Anchor.TopRight, Origin = Anchor.TopRight, Colour = ColourInfo.GradientHorizontal(none, colour) },
                top = new Box { RelativeSizeAxes = Axes.Both, Height = 0, Colour = ColourInfo.GradientVertical(colour, none) },
                bottom = new Box { RelativeSizeAxes = Axes.Both, Height = 0, Anchor = Anchor.BottomLeft, Origin = Anchor.BottomLeft, Colour = ColourInfo.GradientVertical(none, colour) },
            };
        }

        private float shown;

        protected override void Update()
        {
            base.Update();

            shown += (Math.Max(0, Fill - 0.4f) / 0.6f - shown) * (float)Math.Min(1, Time.Elapsed / 600);

            float t = (float)(Time.Current / 1000);
            left.Width = size(t * 1.1f);
            right.Width = size(t * 1.3f + 2);
            top.Height = size(t * 0.9f + 4) * 1.2f;
            bottom.Height = size(t * 1.2f + 1) * 1.2f;
            Alpha = shown * 0.6f;

            float size(float phase) => shown * (0.13f + 0.05f * MathF.Sin(phase) + 0.02f * MathF.Sin(phase * 2.7f));
        }
    }
}
