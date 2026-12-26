// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using System.Linq;
using osu.Framework.Bindables;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Containers;
using osu.Framework.Graphics.Shapes;
using osu.Framework.Graphics.Sprites;
using osu.Framework.Localisation;
using osu.Game.Configuration;
using osu.Game.Graphics;
using osu.Game.Rulesets.Catch.Objects;
using osu.Game.Rulesets.Catch.UI;
using osu.Game.Rulesets.Mods;
using osu.Game.Rulesets.UI;
using osuTK;
using osuTK.Graphics;

namespace osu.Game.Rulesets.Catch.Mods
{
    /// <summary>
    /// Shows where to go next. It never moves the catcher.
    /// </summary>
    public partial class CatchModCatchGuide : Mod, ICheatMod, IApplicableToDrawableRuleset<CatchHitObject>
    {
        public override string Name => "Catch Guide";
        public override string Acronym => "CGD";
        public override IconUsage? Icon => OsuIcon.ModTsgCatchGuide;
        public override ModType Type => ModType.Cheats;
        public override LocalisableString Description => "Left, left, right... no, the other right.";
        public override bool Ranked => true; // in rankings of its own
        public override bool ValidForMultiplayer => false;
        public override bool ValidForMultiplayerAsFreeMod => false;
        public override Type[] IncompatibleMods => new[] { typeof(ModAutoplay) };

        [SettingSource("How far ahead", "How many seconds before its time a movement is shown.", 0)]
        public BindableDouble Ahead { get; } = new BindableDouble(0.9) { MinValue = 0.3, MaxValue = 2, Precision = 0.1 };

        [SettingSource("Size", "The size of the arrows.", 1)]
        public BindableFloat Size { get; } = new BindableFloat(1) { MinValue = 0.5f, MaxValue = 2, Precision = 0.1f };

        [SettingSource("Follow the plate", "The arrows move with the plate instead of staying in the middle.", 2)]
        public BindableBool FollowPlate { get; } = new BindableBool();

        [SettingSource("Show the place", "A strip where the middle of the plate should be.", 3)]
        public BindableBool ShowPlace { get; } = new BindableBool(true);

        public void ApplyToDrawableRuleset(DrawableRuleset<CatchHitObject> drawableRuleset)
        {
            var playfield = (CatchPlayfield)drawableRuleset.Playfield;
            playfield.CatcherArea.Add(new GuideDisplay(this, playfield, new CatchRoute(drawableRuleset.Objects)));
        }

        /// <summary>
        /// Arrows which fall to a line above the plate. When one is there, it's time for the movement.
        /// </summary>
        public partial class GuideDisplay : CompositeDrawable
        {
            private const int most_arrows = 20;

            /// <summary>Where the line is, above the plate.</summary>
            private const float line = -45;

            private const float height = 250;

            /// <summary>A break which is shown as a bar, in real time.</summary>
            private const double long_stop = 250;

            private readonly CatchModCatchGuide mod;
            private readonly CatchPlayfield playfield;
            private readonly CatchRoute route;

            private readonly GuideArrow[] arrows = Enumerable.Range(0, most_arrows).Select(_ => new GuideArrow()).ToArray();
            private readonly Circle[] stops = Enumerable.Range(0, most_arrows).Select(_ => new Circle { Width = 6, Anchor = Anchor.TopCentre, Origin = Anchor.BottomCentre, Alpha = 0 }).ToArray();

            private readonly Container lane;
            private readonly Circle place;

            private CatchRoute.Stand[]? wholeRoute;

            public GuideDisplay(CatchModCatchGuide mod, CatchPlayfield playfield, CatchRoute route)
            {
                this.mod = mod;
                this.playfield = playfield;
                this.route = route;

                RelativeSizeAxes = Axes.Both;

                InternalChildren = new Drawable[]
                {
                    place = new Circle { Height = 5, Y = -4, Origin = Anchor.CentreLeft, Colour = Color4.White, Alpha = 0 },
                    lane = new Container
                    {
                        Origin = Anchor.TopCentre,
                        X = CatchPlayfield.CENTER_X,
                        Children = new Drawable[]
                        {
                            new Circle { Size = new Vector2(120, 3), Anchor = Anchor.TopCentre, Origin = Anchor.Centre, Y = line, Alpha = 0.6f },
                            new Container { RelativeSizeAxes = Axes.Both, Children = stops },
                            new Container { RelativeSizeAxes = Axes.Both, Children = arrows },
                        }
                    },
                };
            }

            protected override void Update()
            {
                base.Update();

                var catcher = playfield.Catcher;
                float reach = catcher.CatchWidth / 2;

                // the size of the plate is known only when the game starts.
                wholeRoute ??= route.GetWholeRoute(reach);

                double time = playfield.Time.Current;
                double rate = Math.Max(0.01, playfield.Clock.Rate);
                double ahead = mod.Ahead.Value * 1000 * rate;

                lane.X = mod.FollowPlate.Value ? catcher.X : CatchPlayfield.CENTER_X;

                int shown = 0;
                int stopped = 0;
                double free = time;
                CatchRoute.Stand? now = null;

                foreach (var step in route.GetSteps(wholeRoute, catcher.X, time, ahead, reach, rate))
                {
                    if (shown == most_arrows)
                        break;

                    // a fruit has to be caught here first, or this is where to go.
                    now ??= step.Place;

                    float y = positionAt(step.Start, time, ahead);

                    if (step.Start - free > long_stop * rate)
                        showStop(ref stopped, positionAt(free, time, ahead), y);

                    arrows[shown++].Show(step.Distance, y, mod.Size.Value, step.Start <= time);
                    free = Math.Max(step.End, step.Start);
                }

                if (shown == 0 || (shown < most_arrows && time + ahead - free > long_stop * rate))
                    showStop(ref stopped, positionAt(free, time, ahead), positionAt(time + ahead, time, ahead));

                for (int i = shown; i < most_arrows; i++)
                    arrows[i].Alpha = 0;
                for (int i = stopped; i < most_arrows; i++)
                    stops[i].Alpha = 0;

                place.Alpha = mod.ShowPlace.Value && now != null ? 0.7f : 0;

                if (now is CatchRoute.Stand target)
                {
                    float left = Math.Clamp(target.Left, 0, CatchPlayfield.WIDTH - 6);
                    place.X = left;
                    place.Width = Math.Max(6, Math.Clamp(target.Right, 0, CatchPlayfield.WIDTH) - left);
                }
            }

            private static float positionAt(double at, double time, double ahead) => line - height * (float)Math.Clamp((at - time) / ahead, 0, 1);

            private void showStop(ref int stopped, float bottom, float top)
            {
                if (stopped == most_arrows)
                    return;

                // not under the arrows at its ends.
                float length = bottom - top - 24 * mod.Size.Value;

                if (length < 6)
                    return;

                var stop = stops[stopped++];
                stop.Y = bottom - 12 * mod.Size.Value;
                stop.Height = length;
                stop.Alpha = 0.35f;
            }
        }

        private partial class GuideArrow : CompositeDrawable
        {
            private static readonly Color4 left_colour = new Color4(102, 204, 255, 255);
            private static readonly Color4 right_colour = new Color4(255, 204, 34, 255);

            private const float icon_size = 22;

            private readonly SpriteIcon[] icons;

            private int direction;
            private int length;

            public GuideArrow()
            {
                Anchor = Anchor.TopCentre;
                Origin = Anchor.CentreLeft;
                Alpha = 0;
                InternalChildren = icons = Enumerable.Range(0, 3).Select(i => new SpriteIcon { Size = new Vector2(icon_size), Shadow = true, X = i * icon_size * 0.6f }).ToArray();
            }

            public void Show(float distance, float y, float scale, bool due)
            {
                int newDirection = Math.Sign(distance);

                // a step, half of the playfield, or to its other side.
                int newLength = Math.Abs(distance) < 70 ? 1 : Math.Abs(distance) < 200 ? 2 : 3;

                if (newDirection != direction || newLength != length)
                {
                    direction = newDirection;
                    length = newLength;

                    for (int i = 0; i < icons.Length; i++)
                    {
                        icons[i].Icon = direction < 0 ? FontAwesome.Solid.ChevronLeft : FontAwesome.Solid.ChevronRight;
                        icons[i].Alpha = i < length ? 1 : 0;
                        icons[i].X = i * icon_size * 0.6f;
                    }

                    Size = new Vector2(icon_size * (1 + (length - 1) * 0.6f), icon_size);
                    Origin = direction < 0 ? Anchor.CentreRight : Anchor.CentreLeft;
                    Colour = direction < 0 ? left_colour : right_colour;
                }

                X = direction * 8;
                Y = y;
                Scale = new Vector2(due ? scale * 1.35f : scale);
                Alpha = 1;
            }
        }
    }
}
