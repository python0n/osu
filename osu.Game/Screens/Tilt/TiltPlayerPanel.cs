// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using System.Linq;
using osu.Framework.Allocation;
using osu.Framework.Extensions.Color4Extensions;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Colour;
using osu.Framework.Graphics.Containers;
using osu.Framework.Graphics.Cursor;
using osu.Framework.Graphics.Shapes;
using osu.Framework.Graphics.Sprites;
using osu.Framework.Localisation;
using osu.Game.Graphics;
using osu.Game.Graphics.Containers;
using osu.Game.Graphics.Sprites;
using osu.Game.Graphics.UserInterface;
using osu.Game.Localisation;
using osu.Game.Online.API.Requests.Responses;
using osuTK;
using osuTK.Graphics;

namespace osu.Game.Screens.Tilt
{
    /// <summary>
    /// A player at the table: the avatar, how tilted they are and what is on them.
    /// </summary>
    public partial class TiltPlayerPanel : CompositeDrawable
    {
        public readonly TiltAvatar Avatar;

        private readonly bool boss;

        private OsuSpriteText name = null!;
        private Box fill = null!;
        private TiltCounter tilt = null!;
        private OsuSpriteText limit = null!;
        private FillFlowContainer marks = null!;
        private Container bubble = null!;
        private OsuTextFlowContainer bubbleText = null!;

        private long lastEmote;

        /// <param name="avatarSize">Side of the avatar.</param>
        /// <param name="boss">Whether to put a crown next to the name.</param>
        public TiltPlayerPanel(float avatarSize, bool boss)
        {
            this.boss = boss;
            Avatar = new TiltAvatar(avatarSize) { Anchor = Anchor.TopCentre, Origin = Anchor.TopCentre };
            AutoSizeAxes = Axes.Y;
            Width = Math.Max(300, avatarSize * 1.8f);
        }

        [BackgroundDependencyLoader]
        private void load()
        {
            InternalChildren = new Drawable[]
            {
                new FillFlowContainer
                {
                    RelativeSizeAxes = Axes.X,
                    AutoSizeAxes = Axes.Y,
                    Direction = FillDirection.Vertical,
                    Spacing = new Vector2(6),
                    Children = new Drawable[]
                    {
                        Avatar,
                        new FillFlowContainer
                        {
                            Anchor = Anchor.TopCentre,
                            Origin = Anchor.TopCentre,
                            AutoSizeAxes = Axes.Both,
                            Direction = FillDirection.Horizontal,
                            Spacing = new Vector2(7),
                            Margin = new MarginPadding { Top = 6 },
                            Children = new Drawable[]
                            {
                                new SpriteIcon
                                {
                                    Icon = FontAwesome.Solid.Crown,
                                    Size = new Vector2(boss ? 16 : 0, 16),
                                    Alpha = boss ? 1 : 0,
                                    Colour = Color4Extensions.FromHex(@"ffd966"),
                                    Anchor = Anchor.CentreLeft,
                                    Origin = Anchor.CentreLeft,
                                },
                                name = new OsuSpriteText { Font = OsuFont.TorusAlternate.With(size: 20, weight: FontWeight.SemiBold), Anchor = Anchor.CentreLeft, Origin = Anchor.CentreLeft },
                            }
                        },
                        new CircularContainer
                        {
                            Anchor = Anchor.TopCentre,
                            Origin = Anchor.TopCentre,
                            RelativeSizeAxes = Axes.X,
                            Height = 28,
                            Masking = true,
                            BorderThickness = 2,
                            BorderColour = Color4.White.Opacity(0.35f),
                            Children = new Drawable[]
                            {
                                new Box { RelativeSizeAxes = Axes.Both, Colour = Color4.Black.Opacity(0.45f) },
                                fill = new Box
                                {
                                    RelativeSizeAxes = Axes.Both,
                                    Width = 0,
                                    Colour = ColourInfo.GradientHorizontal(Color4Extensions.FromHex(@"ffb347"), Color4Extensions.FromHex(@"ff3d5a")),
                                },
                                new FillFlowContainer
                                {
                                    AutoSizeAxes = Axes.Both,
                                    Direction = FillDirection.Horizontal,
                                    Anchor = Anchor.Centre,
                                    Origin = Anchor.Centre,
                                    Children = new Drawable[]
                                    {
                                        tilt = new TiltCounter { Anchor = Anchor.CentreLeft, Origin = Anchor.CentreLeft },
                                        limit = new OsuSpriteText { Font = OsuFont.Default.With(size: 16, weight: FontWeight.SemiBold), Anchor = Anchor.CentreLeft, Origin = Anchor.CentreLeft },
                                    }
                                },
                            }
                        },
                        marks = new FillFlowContainer
                        {
                            Anchor = Anchor.TopCentre,
                            Origin = Anchor.TopCentre,
                            AutoSizeAxes = Axes.Both,
                            Direction = FillDirection.Horizontal,
                            Spacing = new Vector2(6),
                        },
                    }
                },
                bubble = new Container
                {
                    AutoSizeAxes = Axes.Both,
                    Anchor = Anchor.TopCentre,
                    Origin = Anchor.BottomLeft,
                    Position = new Vector2(Avatar.Width * 0.36f, 52),
                    Masking = true,
                    CornerRadius = 14,
                    Alpha = 0,
                    Children = new Drawable[]
                    {
                        new Box { RelativeSizeAxes = Axes.Both, Colour = Color4.White },
                        bubbleText = new OsuTextFlowContainer(t =>
                        {
                            t.Font = OsuFont.Default.With(size: 17, weight: FontWeight.SemiBold);
                            t.Colour = Color4Extensions.FromHex(@"2b2333");
                        })
                        {
                            AutoSizeAxes = Axes.Both,
                            MaximumSize = new Vector2(260, float.MaxValue),
                            Margin = new MarginPadding { Horizontal = 14, Vertical = 9 },
                        },
                    }
                },
            };
        }

        public void Show(APIDuel.Player player, bool showCards)
        {
            name.Text = player.Name;
            Avatar.Fill = player.Fill;
            tilt.Current.Value = player.Tilt;
            limit.Text = $@" / {player.Limit}";
            fill.ResizeWidthTo(player.Fill, 900, Easing.OutQuint);

            marks.Clear();
            // tsgsama plays without cards, and has nothing to spend tokens on
            if (!player.IsProgram) marks.Add(new Mark(FontAwesome.Solid.TicketAlt, player.Tokens.ToString(), Color4Extensions.FromHex(@"ffd966"), TsgText.Of(@"Tokens: for other maps and for getting rid of a rule")));
            if (showCards && !player.IsProgram) marks.Add(new Mark(FontAwesome.Solid.LayerGroup, player.CardsCount.ToString(), Color4Extensions.FromHex(@"c9a2ff"), TsgText.Of(@"Cards in hand")));
            if (player.Calm > 0) marks.Add(new Mark(FontAwesome.Solid.MugHot, $@"-{player.Calm}", Color4Extensions.FromHex(@"7af0e4"), TsgText.Of(@"Warm hands: less tilt from each map")));
            if (player.Shaky > 0) marks.Add(new Mark(FontAwesome.Solid.HandPaper, @"+2", Color4Extensions.FromHex(@"ff7b7b"), TsgText.Of(@"Shaky hands: more tilt from each map, rounds left: {0}", player.Shaky)));
            if (player.Mods.Any()) marks.Add(new Mark(FontAwesome.Solid.Gift, string.Join(@" ", player.Mods), Color4Extensions.FromHex(@"ff9ccf"), TsgText.Of(@"The next map is with these mods")));

            if (player.LastEmote is APIDuel.Emote emote && emote.Number > lastEmote)
            {
                Avatar.Emote(emote.Name);
                lastEmote = emote.Number;
            }
        }

        public void Say(LocalisableString text)
        {
            bubbleText.Text = text;
            bubble.ClearTransforms();
            bubble.ScaleTo(0.6f).FadeIn(80).ScaleTo(1, 450, Easing.OutBack).Delay(2600).FadeOut(300);
        }

        private partial class Mark : CircularContainer, IHasTooltip
        {
            public LocalisableString TooltipText { get; }

            public Mark(IconUsage icon, string text, Color4 colour, LocalisableString tooltip)
            {
                TooltipText = tooltip;
                AutoSizeAxes = Axes.Both;
                Masking = true;
                Children = new Drawable[]
                {
                    new Box { RelativeSizeAxes = Axes.Both, Colour = Color4.Black.Opacity(0.45f) },
                    new FillFlowContainer
                    {
                        AutoSizeAxes = Axes.Both,
                        Direction = FillDirection.Horizontal,
                        Spacing = new Vector2(5),
                        Margin = new MarginPadding { Horizontal = 10, Vertical = 4 },
                        Children = new Drawable[]
                        {
                            new SpriteIcon { Icon = icon, Size = new Vector2(13), Colour = colour, Anchor = Anchor.CentreLeft, Origin = Anchor.CentreLeft },
                            new OsuSpriteText { Text = text, Font = OsuFont.Default.With(size: 15, weight: FontWeight.Bold), Anchor = Anchor.CentreLeft, Origin = Anchor.CentreLeft },
                        }
                    }
                };
            }
        }

        private partial class TiltCounter : RollingCounter<int>
        {
            protected override double RollingDuration => 900;
            protected override Easing RollingEasing => Easing.OutQuint;

            protected override LocalisableString FormatCount(int count) => count.ToString();

            protected override OsuSpriteText CreateSpriteText() => new OsuSpriteText { Font = OsuFont.Default.With(size: 19, weight: FontWeight.Bold) };
        }
    }
}
