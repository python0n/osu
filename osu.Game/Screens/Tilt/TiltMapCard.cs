// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using osu.Framework.Allocation;
using osu.Framework.Extensions.Color4Extensions;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Colour;
using osu.Framework.Graphics.Containers;
using osu.Framework.Graphics.Shapes;
using osu.Framework.Graphics.Sprites;
using osu.Framework.Input.Events;
using osu.Game.Beatmaps.Drawables;
using osu.Game.Graphics;
using osu.Game.Graphics.Backgrounds;
using osu.Game.Graphics.Sprites;
using osu.Game.Online.API.Requests.Responses;
using osuTK;
using osuTK.Graphics;

namespace osu.Game.Screens.Tilt
{
    /// <summary>
    /// One of the three maps on the table. Face up it shows its power, and its cover once it is known which map it is.
    /// </summary>
    public partial class TiltMapCard : CompositeDrawable
    {
        public static readonly Vector2 SIZE = new Vector2(196, 126);

        public Action? Chosen;

        private Container flip = null!;
        private Container front = null!;
        private Container cover = null!;
        private Container back = null!;
        private Container peeked = null!;
        private Box glow = null!;
        private Box powerColour = null!;
        private OsuSpriteText power = null!;
        private OsuSpriteText powerName = null!;
        private OsuSpriteText peekedPower = null!;
        private OsuSpriteText difficulty = null!;
        private SpriteIcon hyped = null!;

        private bool faceUp;
        private bool gone;
        private int coverOf;

        private bool selectable;

        /// <summary>
        /// Whether a click means something now.
        /// </summary>
        public bool Selectable
        {
            get => selectable;
            set
            {
                if (selectable == value) return;

                selectable = value;
                glow.FadeTo(value ? 0.16f : 0, 200);
                if (!value) raise(false);
            }
        }

        /// <param name="covered">Whether it lies face down from the beginning.</param>
        public TiltMapCard(bool covered = false)
        {
            Size = SIZE;
            faceUp = !covered;
        }

        [BackgroundDependencyLoader]
        private void load()
        {
            InternalChild = flip = new Container
            {
                RelativeSizeAxes = Axes.Both,
                Anchor = Anchor.Centre,
                Origin = Anchor.Centre,
                Masking = true,
                CornerRadius = 14,
                BorderThickness = 3,
                BorderColour = Color4.White.Opacity(0.8f),
                EdgeEffect = new osu.Framework.Graphics.Effects.EdgeEffectParameters
                {
                    Type = osu.Framework.Graphics.Effects.EdgeEffectType.Shadow,
                    Colour = Color4.Black.Opacity(0.4f),
                    Radius = 12,
                    Offset = new Vector2(0, 5),
                },
                Children = new Drawable[]
                {
                    front = new Container
                    {
                        RelativeSizeAxes = Axes.Both,
                        Alpha = faceUp ? 1 : 0,
                        Children = new Drawable[]
                        {
                            powerColour = new Box { RelativeSizeAxes = Axes.Both },
                            cover = new Container { RelativeSizeAxes = Axes.Both },
                            new Box { RelativeSizeAxes = Axes.Both, Colour = ColourInfo.GradientVertical(Color4.Black.Opacity(0.05f), Color4.Black.Opacity(0.6f)) },
                            power = new OsuSpriteText { Font = OsuFont.TorusAlternate.With(size: 68, weight: FontWeight.Bold), Anchor = Anchor.Centre, Origin = Anchor.Centre, Y = -16, Shadow = true },
                            powerName = new OsuSpriteText { Font = OsuFont.Default.With(size: 17, weight: FontWeight.Bold), Anchor = Anchor.BottomCentre, Origin = Anchor.BottomCentre, Y = -25, Shadow = true },
                        }
                    },
                    back = new Container
                    {
                        RelativeSizeAxes = Axes.Both,
                        Alpha = faceUp ? 0 : 1,
                        Children = new Drawable[]
                        {
                            new Box { RelativeSizeAxes = Axes.Both, Colour = ColourInfo.GradientVertical(Color4Extensions.FromHex(@"8a3b7a"), Color4Extensions.FromHex(@"4d2450")) },
                            new TrianglesV2 { RelativeSizeAxes = Axes.Both, Colour = Color4.White.Opacity(0.18f), SpawnRatio = 0.7f, Velocity = 0.4f, ScaleAdjust = 0.6f },
                            new OsuSpriteText { Text = @"?", Font = OsuFont.TorusAlternate.With(size: 62, weight: FontWeight.Bold), Anchor = Anchor.Centre, Origin = Anchor.Centre, Colour = Color4.White.Opacity(0.85f) },
                            peeked = new CircularContainer
                            {
                                AutoSizeAxes = Axes.Both,
                                Anchor = Anchor.TopRight,
                                Origin = Anchor.TopRight,
                                Margin = new MarginPadding(8),
                                Masking = true,
                                Alpha = 0,
                                Children = new Drawable[]
                                {
                                    new Box { RelativeSizeAxes = Axes.Both, Colour = Color4.Black.Opacity(0.6f) },
                                    new FillFlowContainer
                                    {
                                        AutoSizeAxes = Axes.Both,
                                        Direction = FillDirection.Horizontal,
                                        Spacing = new Vector2(5),
                                        Margin = new MarginPadding { Horizontal = 10, Vertical = 3 },
                                        Children = new Drawable[]
                                        {
                                            new SpriteIcon { Icon = FontAwesome.Solid.Eye, Size = new Vector2(14), Anchor = Anchor.CentreLeft, Origin = Anchor.CentreLeft },
                                            peekedPower = new OsuSpriteText { Font = OsuFont.Default.With(size: 20, weight: FontWeight.Bold), Anchor = Anchor.CentreLeft, Origin = Anchor.CentreLeft },
                                        }
                                    },
                                }
                            },
                        }
                    },
                    difficulty = new OsuSpriteText { Font = OsuFont.Default.With(size: 14.5f, weight: FontWeight.Bold), Anchor = Anchor.BottomCentre, Origin = Anchor.BottomCentre, Y = -8, Shadow = true },
                    hyped = new SpriteIcon { Icon = FontAwesome.Solid.Fire, Size = new Vector2(24), Margin = new MarginPadding(9), Colour = Color4Extensions.FromHex(@"ffb347"), Alpha = 0 },
                    glow = new Box { RelativeSizeAxes = Axes.Both, Colour = Color4.White, Alpha = 0, Blending = BlendingParameters.Additive },
                }
            };
        }

        public void Show(APIDuel.Slot slot, APITrainingPlan.Map? map)
        {
            bool up = slot.State == @"open" || slot.State == @"revealed";

            if (slot.State == @"gone" || slot.State == @"taken")
            {
                if (!gone) TakeAway(slot.State == @"gone");
                return;
            }

            if (gone)
            {
                gone = false;
                flip.ClearTransforms();
                flip.MoveTo(Vector2.Zero).RotateTo(0).ScaleTo(1).FadeIn(200);
            }

            if (up && slot.Power is int known)
            {
                Color4 colour = TiltInfo.PowerColour(known);
                powerColour.Colour = ColourInfo.GradientVertical(colour, colour.Darken(0.5f));
                power.Text = known.ToString();
                powerName.Text = TiltInfo.Power(known);
            }

            difficulty.Text = slot.Map?.ToString() ?? string.Empty;
            peekedPower.Text = slot.Power?.ToString() ?? string.Empty;
            peeked.FadeTo(slot.Peeked && slot.Power != null ? 1 : 0, 200);
            hyped.FadeTo(slot.Hyped > 1 ? 1 : 0, 200);
            flip.BorderColour = slot.Hyped > 1 ? Color4Extensions.FromHex(@"ffb347") : Color4.White.Opacity(0.8f);

            if (map != null && map.SetID != coverOf)
            {
                coverOf = map.SetID;
                LoadComponentAsync(new OnlineBeatmapSetCover(new APIBeatmapSet { OnlineID = map.SetID, Covers = BeatmapSetOnlineCovers(map.SetID) })
                {
                    RelativeSizeAxes = Axes.Both,
                    FillMode = FillMode.Fill,
                    Anchor = Anchor.Centre,
                    Origin = Anchor.Centre,
                }, c =>
                {
                    cover.Child = c;
                    c.FadeInFromZero(300);
                });
            }
            else if (map == null)
            {
                coverOf = 0;
                cover.Clear();
            }

            turn(up);
        }

        internal static osu.Game.Beatmaps.BeatmapSetOnlineCovers BeatmapSetOnlineCovers(int set) => new osu.Game.Beatmaps.BeatmapSetOnlineCovers
        {
            Cover = $@"https://assets.ppy.sh/beatmaps/{set}/covers/cover.jpg",
        };

        private void turn(bool up)
        {
            if (faceUp == up) return;

            faceUp = up;
            flip.ScaleTo(new Vector2(0, 1.06f), 130, Easing.InSine).Then().ScaleTo(1, 260, Easing.OutBack);
            front.Delay(130).FadeTo(up ? 1 : 0);
            back.Delay(130).FadeTo(up ? 0 : 1);
        }

        /// <param name="broken">Whether it is smashed instead of taken.</param>
        public void TakeAway(bool broken)
        {
            Selectable = false;
            gone = true;
            coverOf = 0;

            if (broken)
            {
                flip.RotateTo(-6, 60).Then().RotateTo(8, 60).Then().RotateTo(22, 400, Easing.InQuad);
                flip.Delay(120).MoveToY(90, 400, Easing.InQuad);
                flip.Delay(120).FadeOut(400, Easing.InQuad);
            }
            else
                flip.ScaleTo(0.8f, 250, Easing.OutQuint).FadeTo(0.25f, 250);
        }

        private void raise(bool up)
        {
            this.ScaleTo(up ? 1.07f : 1, 250, Easing.OutQuint);
            flip.MoveToY(up ? -6 : 0, 250, Easing.OutQuint);
        }

        protected override bool OnHover(HoverEvent e)
        {
            if (selectable) raise(true);
            return base.OnHover(e);
        }

        protected override void OnHoverLost(HoverLostEvent e)
        {
            if (!gone) raise(false);
            base.OnHoverLost(e);
        }

        protected override bool OnClick(ClickEvent e)
        {
            if (!selectable) return false;

            Chosen?.Invoke();
            return true;
        }
    }
}
