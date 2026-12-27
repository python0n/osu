// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System.Linq;
using osu.Framework.Allocation;
using osu.Framework.Extensions.Color4Extensions;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Containers;
using osu.Framework.Graphics.Shapes;
using osu.Framework.Graphics.Sprites;
using osu.Framework.Localisation;
using osu.Game.Graphics;
using osu.Game.Graphics.Sprites;
using osu.Game.Localisation;
using osu.Game.Online.API.Requests.Responses;
using osuTK;
using osuTK.Graphics;

namespace osu.Game.Screens.Tilt
{
    /// <summary>
    /// The maps both players took are turned over, before they are played.
    /// </summary>
    public partial class TiltReveal : CompositeDrawable
    {
        public const double DURATION = 3600;

        private const double turned_after = 700;
        private const float column = 250;

        private readonly APIDuel duel;
        private readonly APIDuel.Taken[] taken;

        public TiltReveal(APIDuel duel, APIDuel.Event e)
        {
            this.duel = duel;
            taken = e.Plays.OrderBy(p => p.Seat == duel.Seat ? 0 : 1).ToArray();

            Anchor = Anchor.Centre;
            Origin = Anchor.Centre;
            AutoSizeAxes = Axes.Both;
        }

        [BackgroundDependencyLoader]
        private void load()
        {
            FillFlowContainer columns;

            InternalChildren = new Drawable[]
            {
                CreateBackground(Color4Extensions.FromHex(@"ff7ab8")),
                columns = new FillFlowContainer
                {
                    AutoSizeAxes = Axes.Both,
                    Direction = FillDirection.Horizontal,
                    Margin = new MarginPadding { Horizontal = 16, Vertical = 20 },
                },
            };

            for (int i = 0; i < taken.Length; i++)
                columns.Add(create(taken[i], i));
        }

        private Drawable create(APIDuel.Taken play, int index)
        {
            var card = new TiltMapCard(true) { Anchor = Anchor.TopCentre, Origin = Anchor.TopCentre };
            var map = play.Beatmap;

            var about = new FillFlowContainer
            {
                Anchor = Anchor.TopCentre,
                Origin = Anchor.TopCentre,
                RelativeSizeAxes = Axes.X,
                AutoSizeAxes = Axes.Y,
                Direction = FillDirection.Vertical,
                Alpha = 0,
                Children = new Drawable[]
                {
                    CreateLine(map.Title, 17, FontWeight.Bold, column),
                    CreateLine(map.DifficultyName, 14, FontWeight.SemiBold, column),
                    CreateLine($@"{map.Stars:0.00}*  {map.Length / 60}:{map.Length % 60:00}", 14, FontWeight.Regular, column),
                }
            };

            // one after another, the opponent is the last one
            double when = turned_after + index * 450;
            Scheduler.AddDelayed(() =>
            {
                card.Show(new APIDuel.Slot { State = @"revealed", Power = play.Power }, map);
                about.Delay(200).FadeIn(250);
            }, when);

            return new FillFlowContainer
            {
                Width = column,
                AutoSizeAxes = Axes.Y,
                Direction = FillDirection.Vertical,
                Spacing = new Vector2(0, 10),
                Children = new Drawable[]
                {
                    CreateLine(play.Seat == duel.Seat ? TsgText.Of(@"You took") : TsgText.Of(@"{0} took", duel.Opponent.Name), 20, FontWeight.Bold, column),
                    card,
                    about,
                }
            };
        }

        internal static Drawable CreateBackground(Color4 border) => new Container
        {
            RelativeSizeAxes = Axes.Both,
            Masking = true,
            CornerRadius = 18,
            BorderThickness = 3,
            BorderColour = border,
            Child = new Box { RelativeSizeAxes = Axes.Both, Colour = Color4Extensions.FromHex(@"1c1422").Opacity(0.96f) },
        };

        internal static Drawable CreateLine(LocalisableString text, float size, FontWeight weight, float width) => new TruncatingSpriteText
        {
            Anchor = Anchor.TopCentre,
            Origin = Anchor.TopCentre,
            MaxWidth = width - 16,
            Text = text,
            Font = OsuFont.Default.With(size: size, weight: weight),
        };

        protected override void LoadComplete()
        {
            base.LoadComplete();

            this.ScaleTo(0.7f).FadeInFromZero(150).ScaleTo(1, 350, Easing.OutBack)
                .Delay(DURATION - 250).FadeOut(200).ScaleTo(0.92f, 200).Expire();
        }
    }
}
