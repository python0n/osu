// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System.Linq;
using osu.Framework.Allocation;
using osu.Framework.Extensions.Color4Extensions;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Containers;
using osu.Framework.Graphics.Shapes;
using osu.Game.Graphics;
using osu.Game.Localisation;
using osu.Game.Online.API.Requests.Responses;
using osu.Game.Utils;
using osuTK;

namespace osu.Game.Screens.Tilt
{
    /// <summary>
    /// How both players did on their maps of a round.
    /// </summary>
    public partial class TiltResults : CompositeDrawable
    {
        public const double DURATION = 4800;

        private const float column = 280;

        private readonly APIDuel duel;
        private readonly APIDuel.Event round;

        public TiltResults(APIDuel duel, APIDuel.Event round)
        {
            this.duel = duel;
            this.round = round;

            Anchor = Anchor.Centre;
            Origin = Anchor.Centre;
            AutoSizeAxes = Axes.Both;
        }

        [BackgroundDependencyLoader]
        private void load()
        {
            InternalChildren = new Drawable[]
            {
                TiltReveal.CreateBackground(Color4Extensions.FromHex(@"7ab8ff")),
                new FillFlowContainer
                {
                    AutoSizeAxes = Axes.Both,
                    Direction = FillDirection.Horizontal,
                    Margin = new MarginPadding { Horizontal = 16, Vertical = 20 },
                    ChildrenEnumerable = round.Plays.OrderBy(p => p.Seat == duel.Seat ? 0 : 1).Select(create),
                },
            };
        }

        private Drawable create(APIDuel.Taken play)
        {
            bool gaveUp = play.Accuracy == null;
            string mods = play.Mods.Count > 0 ? $@" +{string.Concat(play.Mods)}" : string.Empty;

            return new FillFlowContainer
            {
                Width = column,
                AutoSizeAxes = Axes.Y,
                Direction = FillDirection.Vertical,
                Spacing = new Vector2(0, 5),
                Children = new[]
                {
                    TiltReveal.CreateLine(duel.Players[play.Seat].Name, 22, FontWeight.Bold, column),
                    TiltReveal.CreateLine(play.Beatmap.Title, 15, FontWeight.SemiBold, column),
                    TiltReveal.CreateLine($@"{play.Beatmap.DifficultyName} {play.Beatmap.Stars:0.00}*{mods}", 13.5f, FontWeight.Regular, column),
                    TiltReveal.CreateLine(gaveUp ? @"-" : play.Accuracy!.Value.FormatAccuracy(), 38, FontWeight.Bold, column),
                    TiltReveal.CreateLine(gaveUp ? TsgText.Of(@"gave the map up") : TsgText.Of(@"misses: {0}, combo: {1}x", play.Misses, play.MaxCombo ?? 0), 16, FontWeight.SemiBold, column),
                    new Container
                    {
                        Anchor = Anchor.TopCentre,
                        Origin = Anchor.TopCentre,
                        AutoSizeAxes = Axes.Both,
                        Margin = new MarginPadding { Top = 8 },
                        Masking = true,
                        CornerRadius = 8,
                        Children = new Drawable[]
                        {
                            new Box { RelativeSizeAxes = Axes.Both, Colour = TiltInfo.PowerColour(play.Gained).Opacity(0.55f) },
                            new Container
                            {
                                AutoSizeAxes = Axes.Both,
                                Padding = new MarginPadding { Horizontal = 14, Vertical = 5 },
                                Child = TiltReveal.CreateLine(TsgText.Of(@"power {0}, {1} tilt", play.Power, play.Gained > 0 ? $@"+{play.Gained}" : play.Gained.ToString()), 18, FontWeight.Bold, column),
                            },
                        }
                    },
                }
            };
        }

        protected override void LoadComplete()
        {
            base.LoadComplete();
            this.ScaleTo(0.7f).FadeInFromZero(150).ScaleTo(1, 350, Easing.OutBack);
        }

        public void Close() => this.FadeOut(200).ScaleTo(0.92f, 200).Expire();
    }
}
