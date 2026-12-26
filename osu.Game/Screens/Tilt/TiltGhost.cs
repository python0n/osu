// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using osu.Framework.Allocation;
using osu.Framework.Extensions.Color4Extensions;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Containers;
using osu.Framework.Graphics.Shapes;
using osu.Framework.Graphics.Sprites;
using osu.Framework.Utils;
using osuTK;
using osuTK.Graphics;

namespace osu.Game.Screens.Tilt
{
    /// <summary>
    /// A ghost of a wasted note: a hit circle with eyes and an approach circle instead of a halo.
    /// </summary>
    public partial class TiltGhost : CompositeDrawable
    {
        private readonly string? ghost;

        private Container body = null!;
        private Container eyes = null!;
        private CircularContainer halo = null!;

        /// <param name="ghost">Its name on the server, null for a nameless one.</param>
        public TiltGhost(string? ghost = null)
        {
            this.ghost = ghost;
            Size = new Vector2(80);
        }

        [BackgroundDependencyLoader]
        private void load()
        {
            var info = ghost == null ? default : TiltInfo.Ghost(ghost);
            Color4 colour = ghost == null ? new Color4(235, 235, 245, 255) : info.Colour;

            InternalChildren = new Drawable[]
            {
                halo = new CircularContainer
                {
                    RelativeSizeAxes = Axes.Both,
                    Anchor = Anchor.Centre,
                    Origin = Anchor.Centre,
                    Masking = true,
                    BorderThickness = 5,
                    BorderColour = colour,
                    Alpha = 0,
                    Child = new Box { RelativeSizeAxes = Axes.Both, Alpha = 0, AlwaysPresent = true },
                },
                body = new Container
                {
                    RelativeSizeAxes = Axes.Both,
                    Anchor = Anchor.Centre,
                    Origin = Anchor.Centre,
                    Children = new Drawable[]
                    {
                        // the tail: three round pieces under a straight one
                        new Container
                        {
                            RelativeSizeAxes = Axes.Both,
                            Size = new Vector2(0.8f, 0.6f),
                            Anchor = Anchor.BottomCentre,
                            Origin = Anchor.BottomCentre,
                            Colour = colour,
                            Children = new Drawable[]
                            {
                                new Box { RelativeSizeAxes = Axes.Both, Height = 0.75f, Width = 0.97f, Anchor = Anchor.TopCentre, Origin = Anchor.TopCentre, EdgeSmoothness = new Vector2(1, 0) },
                                tail(0), tail(1), tail(2),
                            }
                        },
                        new CircularContainer
                        {
                            RelativeSizeAxes = Axes.Both,
                            Size = new Vector2(0.8f),
                            Anchor = Anchor.TopCentre,
                            Origin = Anchor.TopCentre,
                            Masking = true,
                            Child = new Box { RelativeSizeAxes = Axes.Both, Colour = colour },
                        },
                        eyes = new Container
                        {
                            RelativeSizeAxes = Axes.Both,
                            Size = new Vector2(0.4f, 0.2f),
                            RelativePositionAxes = Axes.Both,
                            Y = -0.12f,
                            Anchor = Anchor.Centre,
                            Origin = Anchor.Centre,
                            Children = new Drawable[] { eye(Anchor.CentreLeft), eye(Anchor.CentreRight) },
                        },
                        new CircularContainer
                        {
                            RelativeSizeAxes = Axes.Both,
                            Size = new Vector2(0.12f, 0.09f),
                            RelativePositionAxes = Axes.Both,
                            Y = 0.08f,
                            Anchor = Anchor.Centre,
                            Origin = Anchor.Centre,
                            Masking = true,
                            Child = new Box { RelativeSizeAxes = Axes.Both, Colour = Color4.Black.Opacity(0.75f) },
                        },
                    }
                },
            };

            if (ghost != null)
            {
                body.Add(new SpriteIcon
                {
                    Icon = info.Icon,
                    RelativeSizeAxes = Axes.Both,
                    Size = new Vector2(0.26f),
                    RelativePositionAxes = Axes.Both,
                    Position = new Vector2(-0.16f, 0.02f),
                    Anchor = Anchor.TopRight,
                    Origin = Anchor.Centre,
                    Rotation = 14,
                    Colour = colour.Darken(0.9f),
                });
            }

            Drawable tail(int number) => new CircularContainer
            {
                RelativeSizeAxes = Axes.Both,
                Size = new Vector2(1 / 3f, 0.5f),
                RelativePositionAxes = Axes.X,
                X = number / 3f,
                Anchor = Anchor.BottomLeft,
                Origin = Anchor.BottomLeft,
                Masking = true,
                Child = new Box { RelativeSizeAxes = Axes.Both },
            };

            Drawable eye(Anchor anchor) => new CircularContainer
            {
                RelativeSizeAxes = Axes.Both,
                Size = new Vector2(0.3f, 1),
                Anchor = anchor,
                Origin = Anchor.Centre,
                Masking = true,
                Child = new Box { RelativeSizeAxes = Axes.Both, Colour = Color4.Black.Opacity(0.8f) },
            };
        }

        protected override void LoadComplete()
        {
            base.LoadComplete();

            double period = RNG.Next(1300, 1900);

            body.MoveToY(-4).Then().MoveToY(5, period, Easing.InOutSine).Then().MoveToY(-4, period, Easing.InOutSine).Loop();
            body.RotateTo(-4).Then().RotateTo(4, period * 1.3, Easing.InOutSine).Then().RotateTo(-4, period * 1.3, Easing.InOutSine).Loop();
            eyes.Delay(RNG.Next(600, 2500)).ScaleTo(new Vector2(1, 0.1f), 70).Then().ScaleTo(1, 90).Loop(RNG.Next(2200, 4200));
            halo.ScaleTo(1.5f).FadeTo(0).Then().FadeTo(0.55f, 500).ScaleTo(1.05f, 1400).Then().FadeOut(150).Loop(900);
        }
    }
}
