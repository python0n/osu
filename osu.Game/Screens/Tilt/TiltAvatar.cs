// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using osu.Framework.Allocation;
using osu.Framework.Audio.Track;
using osu.Framework.Extensions.Color4Extensions;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Containers;
using osu.Framework.Graphics.Shapes;
using osu.Framework.Graphics.Sprites;
using osu.Framework.Input.Events;
using osu.Framework.Utils;
using osu.Game.Beatmaps.ControlPoints;
using osu.Game.Graphics.Containers;
using osu.Game.Online.API.Requests.Responses;
using osu.Game.Users.Drawables;
using osuTK;
using osuTK.Graphics;

namespace osu.Game.Screens.Tilt
{
    /// <summary>
    /// The avatar of a player as a paper puppet with two cursors for hands. It hops to the music, and the closer
    /// its player is to the limit, the worse it holds itself: it dances, then sways, then shakes.
    /// </summary>
    public partial class TiltAvatar : BeatSyncedContainer
    {
        /// <summary>
        /// Called when the avatar is clicked.
        /// </summary>
        public Action? Poked;

        private readonly float size;

        // each layer has its own kind of movement, so they don't cancel each other
        private Container sway = null!;
        private Container hop = null!;
        private Container react = null!;
        private Container face = null!;
        private Container picture = null!;
        private Box blush = null!;
        private Drawable shadow = null!;
        private SpriteIcon anger = null!;
        private Container leftHand = null!;
        private Container rightHand = null!;
        private Container effects = null!;

        private float fill;
        private bool fallen;

        /// <summary>
        /// How close to the limit the player is, from 0 to 1.
        /// </summary>
        public float Fill
        {
            get => fill;
            set
            {
                fill = value;
                if (IsLoaded) updateMood();
            }
        }

        public TiltAvatar(float size)
        {
            this.size = size;
            Size = new Vector2(size * 1.7f, size * 1.35f);
            // otherwise a fast song makes it shiver
            MinimumBeatLength = 280;
        }

        [BackgroundDependencyLoader]
        private void load()
        {
            Children = new[]
            {
                shadow = new CircularContainer
                {
                    Size = new Vector2(size * 0.9f, size * 0.14f),
                    Anchor = Anchor.BottomCentre,
                    Origin = Anchor.Centre,
                    Masking = true,
                    Child = new Box { RelativeSizeAxes = Axes.Both, Colour = Color4.Black.Opacity(0.35f) },
                },
                sway = layer(hop = layer(react = layer(
                    leftHand = hand(-1),
                    rightHand = hand(1),
                    face = new Container
                    {
                        Size = new Vector2(size),
                        Anchor = Anchor.BottomCentre,
                        Origin = Anchor.BottomCentre,
                        Masking = true,
                        CornerRadius = size * 0.26f,
                        BorderThickness = size * 0.035f,
                        BorderColour = Color4.White,
                        Children = new Drawable[]
                        {
                            new Box { RelativeSizeAxes = Axes.Both, Colour = Color4Extensions.FromHex(@"2b2333") },
                            picture = new Container { RelativeSizeAxes = Axes.Both },
                            blush = new Box { RelativeSizeAxes = Axes.Both, Colour = Color4Extensions.FromHex(@"ff2f4e"), Alpha = 0 },
                        }
                    },
                    anger = new SpriteIcon
                    {
                        Icon = FontAwesome.Solid.Bolt,
                        Size = new Vector2(size * 0.24f),
                        Anchor = Anchor.BottomCentre,
                        Origin = Anchor.Centre,
                        Position = new Vector2(size * 0.46f, -size * 0.98f),
                        Colour = Color4Extensions.FromHex(@"ff4d5e"),
                        Alpha = 0,
                    }))),
                effects = new Container { RelativeSizeAxes = Axes.Both },
            };

            Container layer(params Drawable[] children) => new Container
            {
                RelativeSizeAxes = Axes.Both,
                Anchor = Anchor.BottomCentre,
                Origin = Anchor.BottomCentre,
                Children = children,
            };

            Container hand(int side) => new CircularContainer
            {
                Size = new Vector2(size * 0.24f),
                Anchor = Anchor.BottomCentre,
                Origin = Anchor.Centre,
                Position = new Vector2(side * size * 0.63f, -size * 0.32f),
                Masking = true,
                BorderThickness = size * 0.03f,
                BorderColour = Color4.White,
                Child = new Box { RelativeSizeAxes = Axes.Both, Colour = Color4Extensions.FromHex(@"ff7ab8") },
            };
        }

        public APIUser User
        {
            set => Schedule(() => LoadComponentAsync(new DrawableAvatar(value), picture.Add));
        }

        protected override void LoadComplete()
        {
            base.LoadComplete();
            updateMood();
        }

        private void updateMood()
        {
            blush.FadeTo(Math.Max(0, fill - 0.35f) * 0.6f, 600, Easing.OutQuint);
            anger.FadeTo(fill > 0.7f ? 1 : 0, 300);
            face.TransformTo(nameof(BorderColour), (osu.Framework.Graphics.Colour.ColourInfo)Interpolation.ValueAt(fill, Color4.White, Color4Extensions.FromHex(@"ff4d5e"), 0.3, 1), 600, Easing.OutQuint);
        }

        protected override void OnNewBeat(int beatIndex, TimingControlPoint timingPoint, EffectControlPoint effectPoint, ChannelAmplitudes amplitudes)
        {
            base.OnNewBeat(beatIndex, timingPoint, effectPoint, amplitudes);

            if (fallen) return;

            double beat = Math.Clamp(timingPoint.BeatLength, 280, 900);
            int side = beatIndex % 2 == 0 ? 1 : -1;
            float height = size * (0.05f + 0.09f * fill);

            // down, up, and down again when the next beat comes
            hop.ScaleTo(new Vector2(1.06f, 0.93f), beat * 0.12, Easing.OutQuad)
               .Then().ScaleTo(new Vector2(0.98f, 1.04f), beat * 0.25, Easing.OutQuad)
               .Then().ScaleTo(1, beat * 0.5, Easing.InOutSine);
            hop.Delay(beat * 0.1).MoveToY(-height, beat * 0.35, Easing.OutQuad).Then().MoveToY(0, beat * 0.45, Easing.InQuad);
            shadow.Delay(beat * 0.1).ScaleTo(0.86f, beat * 0.35, Easing.OutQuad).Then().ScaleTo(1, beat * 0.45, Easing.InQuad);

            if (fill >= 0.45f)
            {
                // dancing
                hop.RotateTo(side * (5 + 9 * fill), beat * 0.8, Easing.OutBack);
                hop.MoveToX(side * size * 0.06f, beat * 0.8, Easing.OutQuad);
                wave(leftHand, side > 0, beat);
                wave(rightHand, side < 0, beat);
            }
            else
            {
                hop.RotateTo(side * 2, beat, Easing.InOutSine);
                hop.MoveToX(0, beat);
                wave(leftHand, false, beat);
                wave(rightHand, false, beat);
            }
        }

        private void wave(Drawable hand, bool up, double beat) => hand.MoveToY(-size * (up ? 0.86f : 0.32f), beat * 0.7, Easing.OutBack);

        private double nextShake;

        protected override void Update()
        {
            base.Update();

            if (fallen) return;

            // out of rhythm, like someone who is about to fall
            float drunk = Math.Max(0, fill - 0.6f) / 0.4f;
            double t = Time.Current / 1000;
            sway.Rotation = drunk * (7 * MathF.Sin((float)(t * 1.7)) + 4 * MathF.Sin((float)(t * 2.9 + 1)));

            if (fill < 0.85f)
                picture.Position = Vector2.Zero;
            else if (Time.Current >= nextShake)
            {
                nextShake = Time.Current + 70;
                picture.Position = new Vector2(RNG.NextSingle(-1, 1), RNG.NextSingle(-1, 1)) * size * 0.02f;
                face.CornerRadius = size * RNG.NextSingle(0.23f, 0.29f);
            }
        }

        #region Reactions

        /// <summary>
        /// A weak map: disappointment.
        /// </summary>
        public void Sulk()
        {
            start();
            react.ScaleTo(new Vector2(1.18f, 0.72f), 260, Easing.OutQuint).Delay(900).ScaleTo(1, 500, Easing.OutElasticHalf);
            react.RotateTo(-7, 300, Easing.OutQuint).Delay(850).RotateTo(0, 400, Easing.OutQuint);
        }

        /// <summary>
        /// A strong map, and it is loved.
        /// </summary>
        public void Cheer()
        {
            start();
            react.ScaleTo(new Vector2(1.15f, 0.8f), 130, Easing.OutQuad).Then().ScaleTo(new Vector2(0.92f, 1.12f), 160, Easing.OutQuad).Then().Delay(260).ScaleTo(1, 600, Easing.OutElasticHalf);
            react.Delay(130).MoveToY(-size * 0.45f, 270, Easing.OutQuad).Then().MoveToY(0, 260, Easing.InQuad);
            react.Delay(130).RotateTo(360, 530, Easing.InOutQuad).Then().RotateTo(0);
            Hearts(5);
        }

        /// <summary>
        /// Tilt has just gone up.
        /// </summary>
        public void Hurt(int amount)
        {
            start();
            float strength = Math.Clamp(amount / 12f, 0.2f, 1);

            for (int i = 0; i < 6; i++)
                react.Delay(i * 45).MoveToX((i % 2 == 0 ? 1 : -1) * size * 0.12f * strength * (1 - i / 6f), 45);
            react.Delay(280).MoveToX(0, 60);

            blush.FadeTo(0.7f * strength, 60).Then().FadeTo(Math.Max(0, fill - 0.35f) * 0.6f, 700, Easing.OutQuint);
        }

        /// <summary>
        /// At a big tilt the map itself is eaten.
        /// </summary>
        public void Eat(Drawable map)
        {
            start();
            map.Anchor = Anchor.Centre;
            map.Origin = Anchor.Centre;
            effects.Add(map);

            map.MoveToY(-size * 0.9f).ScaleTo(0.7f).FadeInFromZero(120)
               .Then().MoveToY(size * 0.1f, 260, Easing.InQuad).ScaleTo(0.12f, 260, Easing.InQuad).RotateTo(25, 260)
               .Then().FadeOut(30).Expire();

            using (BeginDelayedSequence(380))
            {
                for (int i = 0; i < 3; i++)
                {
                    react.Delay(i * 190).ScaleTo(new Vector2(1.1f, 0.86f), 80, Easing.OutQuad).Then().ScaleTo(new Vector2(0.97f, 1.05f), 90, Easing.OutQuad);
                }

                react.Delay(3 * 190).ScaleTo(1, 400, Easing.OutElasticHalf);
            }
        }

        public void Hearts(int count) => puff(FontAwesome.Solid.Heart, Color4Extensions.FromHex(@"ff7ab8"), count);

        public void Laugh()
        {
            start();
            for (int i = 0; i < 4; i++)
                react.Delay(i * 150).MoveToY(-size * 0.07f, 70, Easing.OutQuad).Then().MoveToY(0, 70, Easing.InQuad);
            react.RotateTo(6, 200).Delay(500).RotateTo(0, 300);
        }

        /// <summary>
        /// The end: everything comes out, also the ghosts of all those notes.
        /// </summary>
        public void Explode()
        {
            start();
            fallen = true;
            hop.ClearTransforms();
            hop.MoveTo(Vector2.Zero, 100).RotateTo(0, 100).ScaleTo(1, 100);

            react.ScaleTo(new Vector2(1.25f, 1.2f), 700, Easing.InQuint)
                 .Then().ScaleTo(new Vector2(1.3f, 0.55f), 120, Easing.OutQuint)
                 .Then().Delay(700).ScaleTo(1, 700, Easing.OutElasticHalf);
            react.Delay(1500).RotateTo(82, 650, Easing.InQuad);

            using (BeginDelayedSequence(720))
            {
                for (int i = 0; i < 22; i++)
                {
                    var miss = new SpriteIcon { Icon = FontAwesome.Solid.Times, Size = new Vector2(size * RNG.NextSingle(0.1f, 0.2f)), Colour = Color4Extensions.FromHex(@"ff4d5e"), Alpha = 0 };
                    throwOut(miss, RNG.NextSingle(-1.6f, 1.6f), RNG.NextSingle(0.6f, 1.6f), i * 18);
                }

                for (int i = 0; i < 4; i++)
                {
                    var ghost = new TiltGhost { Scale = new Vector2(size / 260), Alpha = 0 };
                    ghost.Anchor = ghost.Origin = Anchor.Centre;
                    effects.Add(ghost);
                    ghost.Delay(200 + i * 170).FadeIn(200).MoveTo(new Vector2((i - 1.5f) * size * 0.7f, -size * RNG.NextSingle(0.7f, 1.2f)), 1600, Easing.OutQuint)
                         .Then().MoveToOffset(new Vector2(0, -size * 0.6f), 2600, Easing.InSine).FadeOut(2600, Easing.InQuad).Expire();
                }
            }
        }

        private void throwOut(Drawable what, float x, float y, double delay)
        {
            what.Anchor = Anchor.Centre;
            what.Origin = Anchor.Centre;
            effects.Add(what);

            using (BeginDelayedSequence(delay))
            {
                what.FadeIn(40);
                what.MoveToX(x * size, 1100, Easing.OutQuad);
                what.MoveToY(-y * size, 450, Easing.OutQuad).Then().MoveToY(size, 650, Easing.InQuad);
                what.RotateTo(RNG.Next(-400, 400), 1100);
                what.Delay(850).FadeOut(250).Expire();
            }
        }

        private void puff(IconUsage icon, Color4 colour, int count)
        {
            for (int i = 0; i < count; i++)
            {
                var part = new SpriteIcon
                {
                    Icon = icon,
                    Size = new Vector2(size * RNG.NextSingle(0.12f, 0.2f)),
                    Colour = colour,
                    Anchor = Anchor.Centre,
                    Origin = Anchor.Centre,
                    X = RNG.NextSingle(-0.5f, 0.5f) * size,
                    Alpha = 0,
                };
                effects.Add(part);
                part.Delay(i * 90).FadeIn(100).MoveToY(-size * RNG.NextSingle(0.6f, 1), 900, Easing.OutQuad).Delay(500).FadeOut(400).Expire();
            }
        }

        /// <summary>
        /// Shows a gesture sent by its player.
        /// </summary>
        public void Emote(string name)
        {
            switch (name)
            {
                case @"poke":
                    Poke();
                    break;

                case @"laugh":
                    Laugh();
                    puff(FontAwesome.Solid.LaughSquint, Color4Extensions.FromHex(@"ffd966"), 3);
                    break;

                case @"cry":
                    Sulk();
                    puff(FontAwesome.Solid.Tint, Color4Extensions.FromHex(@"66ccff"), 5);
                    break;

                case @"rage":
                    Hurt(12);
                    puff(FontAwesome.Solid.Bolt, Color4Extensions.FromHex(@"ff4d5e"), 4);
                    break;

                case @"clap":
                    Hearts(3);
                    leftHand.MoveToX(-size * 0.2f, 90).Then().MoveToX(-size * 0.63f, 90).Loop(0, 4);
                    rightHand.MoveToX(size * 0.2f, 90).Then().MoveToX(size * 0.63f, 90).Loop(0, 4);
                    break;
            }
        }

        public void Poke()
        {
            start();
            react.ScaleTo(new Vector2(1.12f, 0.84f), 70, Easing.OutQuad).Then().ScaleTo(1, 600, Easing.OutElasticHalf);
        }

        private void start()
        {
            react.ClearTransforms();
            react.MoveTo(Vector2.Zero, 60).RotateTo(0, 60).ScaleTo(1, 60);
        }

        #endregion

        protected override bool OnClick(ClickEvent e)
        {
            Poke();
            Poked?.Invoke();
            return true;
        }
    }
}
