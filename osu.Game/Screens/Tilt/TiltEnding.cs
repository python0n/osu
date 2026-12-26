// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using System.Collections.Generic;
using System.Linq;
using osu.Framework.Allocation;
using osu.Framework.Extensions.Color4Extensions;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Containers;
using osu.Framework.Graphics.Shapes;
using osu.Framework.Input.Events;
using osu.Framework.Localisation;
using osu.Game.Graphics;
using osu.Game.Graphics.Containers;
using osu.Game.Graphics.Sprites;
using osu.Game.Graphics.UserInterfaceV2;
using osu.Game.Localisation;
using osu.Game.Online.API;
using osu.Game.Online.API.Requests;
using osu.Game.Online.API.Requests.Responses;
using osu.Game.Overlays;
using osuTK;
using osuTK.Graphics;

namespace osu.Game.Screens.Tilt
{
    /// <summary>
    /// The end of a duel, and after a win over tsgsama a ghost to take.
    /// </summary>
    public partial class TiltEnding : Container
    {
        private readonly APIDuel duel;
        private readonly Action close;

        private FillFlowContainer ghosts = null!;
        private OsuSpriteText ghostsTitle = null!;

        [Resolved]
        private IAPIProvider api { get; set; } = null!;

        public TiltEnding(APIDuel duel, Action close)
        {
            this.duel = duel;
            this.close = close;
            RelativeSizeAxes = Axes.Both;
        }

        [BackgroundDependencyLoader]
        private void load(OverlayColourProvider colours)
        {
            bool won = duel.Winner == duel.Seat;
            string loser = (won ? duel.Opponent : duel.Me).Name;
            var mine = duel.Log.Where(e => e.Name == @"played" && e.Seat == duel.Seat).ToArray();

            LocalisableString how = duel.Reason == @"left"
                ? TsgText.Of(@"{0} left the table.", loser)
                : duel.TotalTilt
                    ? TsgText.Of(@"Total tilt: {0} went {1} over the limit!", loser, (won ? duel.Opponent : duel.Me).Tilt - (won ? duel.Opponent : duel.Me).Limit)
                    : TsgText.Of(@"{0} is tilted: {1} out of {2}.", loser, (won ? duel.Opponent : duel.Me).Tilt, (won ? duel.Opponent : duel.Me).Limit);

            FillFlowContainer flow;

            Children = new Drawable[]
            {
                new Box { RelativeSizeAxes = Axes.Both, Colour = Color4.Black.Opacity(0.72f) },
                flow = new FillFlowContainer
                {
                    Anchor = Anchor.Centre,
                    Origin = Anchor.Centre,
                    AutoSizeAxes = Axes.Both,
                    Direction = FillDirection.Vertical,
                    Spacing = new Vector2(12),
                    Children = new Drawable[]
                    {
                        new OsuSpriteText
                        {
                            Text = won ? TsgText.Of(@"You won!") : TsgText.Of(@"You lost"),
                            Font = OsuFont.TorusAlternate.With(size: 58, weight: FontWeight.Bold),
                            Colour = won ? Color4Extensions.FromHex(@"ffd966") : Color4Extensions.FromHex(@"ff7b8f"),
                            Anchor = Anchor.TopCentre,
                            Origin = Anchor.TopCentre,
                        },
                        text(how, 20),
                        text(TsgText.Of(@"Rounds: {0}, your maps: {1}, your misses: {2}", duel.Round, mine.Length, mine.Sum(e => e.Misses)), 17),
                    }
                },
            };

            if (duel.Progress is APIDuel.Story story)
            {
                int wins = story.Wins + (won ? 1 : 0);
                flow.Add(text(TsgText.Of(@"Wins over tsgsama: {0}", wins), 17));

                if (won && story.Offered.Any())
                {
                    flow.Add(ghostsTitle = text(TsgText.Of(@"These flew out of her. You can keep one:"), 20).With(t => t.Margin = new MarginPadding { Top = 14 }));
                    flow.Add(ghosts = new FillFlowContainer
                    {
                        AutoSizeAxes = Axes.Both,
                        Direction = FillDirection.Horizontal,
                        Spacing = new Vector2(16),
                        Anchor = Anchor.TopCentre,
                        Origin = Anchor.TopCentre,
                        ChildrenEnumerable = story.Offered.Select(g => new GhostChoice(g, story.Ghosts.GetValueOrDefault(g)) { Taken = () => take(g) }),
                    });
                }
            }

            flow.Add(new RoundedButton
            {
                Text = TsgText.Of(@"Back"),
                Width = 220,
                Height = 44,
                Anchor = Anchor.TopCentre,
                Origin = Anchor.TopCentre,
                Margin = new MarginPadding { Top = 16 },
                Action = close,
            });

            static OsuSpriteText text(LocalisableString content, float size) => new OsuSpriteText
            {
                Text = content,
                Font = OsuFont.Default.With(size: size, weight: FontWeight.SemiBold),
                Anchor = Anchor.TopCentre,
                Origin = Anchor.TopCentre,
            };
        }

        private bool taking;

        private void take(string ghost)
        {
            if (taking) return;

            taking = true;

            var request = new TakeGhostRequest(ghost);
            request.Success += _ =>
            {
                ghostsTitle.Text = TsgText.Of(@"It is yours now.");

                foreach (var choice in ghosts.OfType<GhostChoice>())
                {
                    if (choice.Ghost == ghost) choice.ScaleTo(1.12f, 500, Easing.OutElasticHalf);
                    else choice.FadeTo(0.15f, 300);
                }
            };
            request.Failure += _ =>
            {
                taking = false;
                ghostsTitle.Text = TsgText.Of(@"TSG did not answer. Try again.");
            };
            api.Queue(request);
        }

        private partial class GhostChoice : CompositeDrawable
        {
            public readonly string Ghost;

            public Action? Taken;

            public GhostChoice(string ghost, int level)
            {
                Ghost = ghost;
                Size = new Vector2(210, 214);

                var info = TiltInfo.Ghost(ghost);

                Masking = true;
                CornerRadius = 16;
                BorderThickness = 2.5f;
                BorderColour = info.Colour;
                InternalChildren = new Drawable[]
                {
                    new Box { RelativeSizeAxes = Axes.Both, Colour = Color4Extensions.FromHex(@"2b2333") },
                    new TiltGhost(ghost) { Anchor = Anchor.TopCentre, Origin = Anchor.TopCentre, Y = 20, Scale = new Vector2(0.95f) },
                    new FillFlowContainer
                    {
                        RelativeSizeAxes = Axes.X,
                        AutoSizeAxes = Axes.Y,
                        Y = 110,
                        Padding = new MarginPadding { Horizontal = 10 },
                        Direction = FillDirection.Vertical,
                        Spacing = new Vector2(4),
                        Children = new Drawable[]
                        {
                            new OsuTextFlowContainer(t => t.Font = OsuFont.Default.With(size: 15, weight: FontWeight.Bold)) { RelativeSizeAxes = Axes.X, AutoSizeAxes = Axes.Y, TextAnchor = Anchor.TopCentre, Text = info.Title },
                            new OsuTextFlowContainer(t => t.Font = OsuFont.Default.With(size: 13)) { RelativeSizeAxes = Axes.X, AutoSizeAxes = Axes.Y, TextAnchor = Anchor.TopCentre, Text = info.Description },
                        }
                    },
                    new OsuSpriteText { Text = level > 0 ? $@"{level} > {level + 1}" : string.Empty, Font = OsuFont.Default.With(size: 14, weight: FontWeight.Bold), Margin = new MarginPadding(10), Colour = info.Colour },
                };
            }

            protected override bool OnHover(HoverEvent e)
            {
                this.MoveToY(-6, 200, Easing.OutQuint);
                return base.OnHover(e);
            }

            protected override void OnHoverLost(HoverLostEvent e)
            {
                this.MoveToY(0, 200, Easing.OutQuint);
                base.OnHoverLost(e);
            }

            protected override bool OnClick(ClickEvent e)
            {
                Taken?.Invoke();
                return true;
            }
        }
    }
}
