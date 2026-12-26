// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using osu.Framework.Allocation;
using osu.Framework.Extensions.Color4Extensions;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Colour;
using osu.Framework.Graphics.Containers;
using osu.Framework.Graphics.Cursor;
using osu.Framework.Graphics.Shapes;
using osu.Framework.Graphics.Sprites;
using osu.Framework.Input.Events;
using osu.Framework.Localisation;
using osu.Game.Graphics;
using osu.Game.Graphics.Containers;
using osu.Game.Graphics.Sprites;
using osuTK;
using osuTK.Graphics;

namespace osu.Game.Screens.Tilt
{
    /// <summary>
    /// A card in the hand, a rule to choose or an entry in the guide.
    /// </summary>
    public partial class TiltHandCard : CompositeDrawable, IHasTooltip
    {
        public static readonly Vector2 SIZE = new Vector2(150, 176);

        public Action? Used;

        private readonly TiltInfo.Entry info;
        private readonly int level;
        private readonly bool usable;
        private readonly bool dim;
        private readonly Color4 colour;

        private Container card = null!;
        private bool chosen;

        /// <param name="info">What is on it.</param>
        /// <param name="level">From 1 to 3, 0 for something without levels.</param>
        /// <param name="usable">Whether a click does something.</param>
        /// <param name="colour">Its upper half.</param>
        /// <param name="dim">Whether to darken it when it is not usable.</param>
        public TiltHandCard(TiltInfo.Entry info, int level, bool usable, Color4 colour, bool dim = true)
        {
            this.info = info;
            this.level = level;
            this.usable = usable;
            this.colour = colour;
            this.dim = dim;
            Size = SIZE;
        }

        [BackgroundDependencyLoader]
        private void load()
        {
            FillFlowContainer levels;

            InternalChild = card = new Container
            {
                RelativeSizeAxes = Axes.Both,
                Anchor = Anchor.BottomCentre,
                Origin = Anchor.BottomCentre,
                Masking = true,
                CornerRadius = 12,
                BorderThickness = 2.5f,
                BorderColour = Color4.White.Opacity(usable ? 0.9f : 0.35f),
                Children = new Drawable[]
                {
                    new Box { RelativeSizeAxes = Axes.Both, Colour = Color4Extensions.FromHex(@"2f2438") },
                    new Box { RelativeSizeAxes = Axes.Both, Height = 0.34f, Colour = ColourInfo.GradientVertical(colour, colour.Darken(0.6f)) },
                    new SpriteIcon { Icon = info.Icon, Size = new Vector2(30), Anchor = Anchor.TopCentre, Origin = Anchor.TopCentre, Y = 14, Shadow = true },
                    levels = new FillFlowContainer
                    {
                        AutoSizeAxes = Axes.Both,
                        Direction = FillDirection.Horizontal,
                        Spacing = new Vector2(3),
                        Anchor = Anchor.TopRight,
                        Origin = Anchor.TopRight,
                        Margin = new MarginPadding(7),
                    },
                    new FillFlowContainer
                    {
                        RelativeSizeAxes = Axes.X,
                        AutoSizeAxes = Axes.Y,
                        Y = 66,
                        Direction = FillDirection.Vertical,
                        Spacing = new Vector2(3),
                        Padding = new MarginPadding { Horizontal = 9 },
                        Children = new Drawable[]
                        {
                            new OsuSpriteText { Text = info.Title, Font = OsuFont.Default.With(size: 15, weight: FontWeight.Bold), Anchor = Anchor.TopCentre, Origin = Anchor.TopCentre },
                            new OsuTextFlowContainer(t => t.Font = OsuFont.Default.With(size: 12.5f))
                            {
                                RelativeSizeAxes = Axes.X,
                                AutoSizeAxes = Axes.Y,
                                TextAnchor = Anchor.TopCentre,
                                Text = info.Description,
                            },
                        }
                    },
                }
            };

            for (int i = 0; i < level; i++)
                levels.Add(new SpriteIcon { Icon = FontAwesome.Solid.Star, Size = new Vector2(9), Colour = Color4Extensions.FromHex(@"ffd966") });

            if (!usable && dim)
                card.Colour = Color4.Gray;
        }

        /// <summary>
        /// Raised while the player points it at a map.
        /// </summary>
        public bool Chosen
        {
            get => chosen;
            set
            {
                chosen = value;
                raise(value || IsHovered);
                card.BorderColour = value ? Color4Extensions.FromHex(@"ffd966") : Color4.White.Opacity(usable ? 0.9f : 0.35f);
            }
        }

        public LocalisableString TooltipText { get; init; }

        private void raise(bool up) => card.MoveToY(up ? -16 : 0, 250, Easing.OutQuint).ScaleTo(up ? 1.06f : 1, 250, Easing.OutQuint);

        protected override bool OnHover(HoverEvent e)
        {
            raise(true);
            return base.OnHover(e);
        }

        protected override void OnHoverLost(HoverLostEvent e)
        {
            if (!chosen) raise(false);
            base.OnHoverLost(e);
        }

        protected override bool OnClick(ClickEvent e)
        {
            if (!usable)
            {
                if (!dim) return false;

                card.MoveToX(6, 40).Then().MoveToX(-6, 60).Then().MoveToX(0, 40);
                return true;
            }

            Used?.Invoke();
            return true;
        }
    }
}
