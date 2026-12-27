// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using System.Collections.Generic;
using System.Linq;
using osu.Framework.Allocation;
using osu.Framework.Bindables;
using osu.Framework.Extensions.Color4Extensions;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Containers;
using osu.Framework.Graphics.Shapes;
using osu.Framework.Graphics.Sprites;
using osu.Framework.Localisation;
using osu.Framework.Screens;
using osu.Game.Graphics;
using osu.Game.Graphics.Containers;
using osu.Game.Graphics.Sprites;
using osu.Game.Graphics.UserInterfaceV2;
using osu.Game.Localisation;
using osu.Game.Online.API;
using osu.Game.Online.API.Requests;
using osu.Game.Online.API.Requests.Responses;
using osu.Game.Overlays;
using osu.Game.Overlays.Notifications;
using osu.Game.Screens.Menu;
using osu.Game.Screens.Training;
using osuTK;

namespace osu.Game.Screens.Tilt
{
    /// <summary>
    /// TSG!tilt: how it is played, how far the player is and a way to the table.
    /// </summary>
    public partial class TiltScreen : OsuScreen
    {
        public static readonly IconUsage ICON = FontAwesome.Solid.Fire;

        private const float width = 960;

        [Cached]
        private readonly OverlayColourProvider colours = new OverlayColourProvider(OverlayColourScheme.Pink);

        [Resolved]
        private IAPIProvider api { get; set; } = null!;

        [Resolved]
        private TiltClient client { get; set; } = null!;

        [Resolved]
        private INotificationOverlay? notifications { get; set; }

        private readonly IBindable<APIDuelState> state = new Bindable<APIDuelState>();

        private TiltWaveContainer waves = null!;
        private FillFlowContainer sections = null!;
        private TiltAvatar avatar = null!;
        private RoundedButton search = null!;
        private RoundedButton withProgram = null!;
        private OsuTextFlowContainer searching = null!;
        private OsuTextFlowContainer progressText = null!;
        private FillFlowContainer ghosts = null!;
        private TiltRanking ranking = null!;

        [BackgroundDependencyLoader]
        private void load()
        {
            InternalChild = waves = new TiltWaveContainer
            {
                RelativeSizeAxes = Axes.Both,
                Children = new Drawable[]
                {
                    new Box { RelativeSizeAxes = Axes.Both, Colour = colours.Background5 },
                    new OsuScrollContainer
                    {
                        RelativeSizeAxes = Axes.Both,
                        Child = sections = new FillFlowContainer
                        {
                            Anchor = Anchor.TopCentre,
                            Origin = Anchor.TopCentre,
                            Width = width,
                            AutoSizeAxes = Axes.Y,
                            Direction = FillDirection.Vertical,
                            Spacing = new Vector2(12),
                            Padding = new MarginPadding { Top = 26, Bottom = 100 },
                            Children = new Drawable[]
                            {
                                createHeader(),
                                new TrainingSection(TsgText.Of(@"What is this?"))
                                {
                                    Child = TrainingSection.CreateText(TsgText.Of(
                                        @"A duel of nerves. Three maps lie face down on the table and you know only how strong they are together. You take one, the opponent takes one of the rest, and you play at the same time. Hard maps and misses tilt you, and whoever reaches their limit first loses. Everybody gets maps of their own level, so a weaker player has a chance too.")),
                                },
                                new TrainingSection(TsgText.Of(@"Your duels"))
                                {
                                    Children = new Drawable[]
                                    {
                                        progressText = TrainingSection.CreateText(string.Empty),
                                        ghosts = new FillFlowContainer { RelativeSizeAxes = Axes.X, AutoSizeAxes = Axes.Y, Direction = FillDirection.Full, Spacing = new Vector2(24), Padding = new MarginPadding { Left = 14, Top = 8 } },
                                    }
                                },
                                new TrainingSection(TsgText.Of(@"Ranking")) { Child = ranking = new TiltRanking() },
                                new TrainingSection(TsgText.Of(@"A round, step by step"))
                                {
                                    Children = new Drawable[]
                                    {
                                        new TrainingStep(1, TsgText.Of(@"Look at the maps"), TsgText.Of(
                                            @"You see the powers of three maps, from 1 (a stroll) to 9 (a wall), and their CS, AR and OD. Take them or ask for other ones: the first change is free, the next ones cost tokens. All maps of a round have a similar length, from half a minute to five minutes.")),
                                        new TrainingStep(2, TsgText.Of(@"They go face down"), TsgText.Of(@"The maps are shuffled, so nobody knows which one is which.")),
                                        new TrainingStep(3, TsgText.Of(@"Play your cards"), TsgText.Of(@"As many as you like, before you take a map. The more tilted you are, the stronger they get, so being close to the limit is not all bad.")),
                                        new TrainingStep(4, TsgText.Of(@"Take a map"), TsgText.Of(
                                            @"It gives you its power in tilt and 1 more for each percent of missed notes, at most 10. A full combo halves the power. It is an ordinary play, so the score counts everywhere. Running out of health does not end it, and it can't be paused.")),
                                        new TrainingStep(5, TsgText.Of(@"Both play at the same time"), TsgText.Of(@"The boss of the table takes one of the two maps you left, and you start together. Both results are shown when you are both done. When both of you go over the limit in the same round, it is a draw and you play on.")),
                                        new TrainingStep(6, TsgText.Of(@"Every second round there is a new rule"), TsgText.Of(
                                            @"The boss of the table makes it up: against tsgsama it is always her, otherwise one of you, drawn at the start. The challenger can agree or have it swapped for tokens. It lasts for one round. You get a token for each map, one more for a strong one and one more for a full combo.")),
                                    }
                                },
                                new TrainingSection(TsgText.Of(@"Cards"))
                                {
                                    Children = new Drawable[]
                                    {
                                        TrainingSection.CreateText(TsgText.Of(@"You get one after each map, better ones after strong maps. You can hold four. Against tsgsama you start with the first five, the others are taught by ghosts, and she plays without cards. Against players you both have all of them.")),
                                        grid(TiltInfo.BASIC_CARDS.Concat(TiltInfo.GHOST_CARDS).Select(c => new TiltHandCard(TiltInfo.Card(c, 1), 0, false, Color4Extensions.FromHex(@"b0408a"), false))),
                                    }
                                },
                                new TrainingSection(TsgText.Of(@"Silly rules"))
                                {
                                    Child = grid(TiltInfo.RULES.Select(r => new TiltHandCard(TiltInfo.Rule(r), 0, false, Color4Extensions.FromHex(@"7a35b8"), false))),
                                },
                                new TrainingSection(TsgText.Of(@"tsgsama and the ghosts"))
                                {
                                    Children = new Drawable[]
                                    {
                                        TrainingSection.CreateText(TsgText.Of(
                                            @"Duels with tsgsama have four levels. Three wins take you to the next one, where she can stand more. After each win ghosts of wasted notes fly out of her and you can keep one. A ghost teaches you a card, and the same one taken again makes it stronger.")),
                                        ghostGrid(),
                                    }
                                },
                                new TrainingSection(TsgText.Of(@"Nerves and titles"))
                                {
                                    Children = new Drawable[]
                                    {
                                        TrainingSection.CreateText(TsgText.Of(
                                            @"Nerves are the points of this mode. A win against a player gives 30, against tsgsama 10, 20, 30 or 40, depending on her level, and a total tilt adds 10 more. A loss takes 10 and leaving the table 20, but you never fall below zero. With the same player 3 duels count in 24 hours.")),
                                        TrainingSection.CreateText(TsgText.Of(
                                            @"They decide your place and your title: Rage quit, Nervous from 50, Calm from 150, Cold blood from 300, Nerves of steel from 500 and Boss of the table from 800. You will find all of it on your profile on the website, under the TSG!tilt switch.")),
                                    }
                                },
                            }
                        }
                    },
                }
            };
        }

        private static Drawable grid(IEnumerable<TiltHandCard> cards) => new FillFlowContainer
        {
            RelativeSizeAxes = Axes.X,
            AutoSizeAxes = Axes.Y,
            Direction = FillDirection.Full,
            Spacing = new Vector2(8, 10),
            ChildrenEnumerable = cards,
        };

        private static Drawable ghostGrid() => new FillFlowContainer
        {
            RelativeSizeAxes = Axes.X,
            AutoSizeAxes = Axes.Y,
            Direction = FillDirection.Full,
            Spacing = new Vector2(10, 22),
            ChildrenEnumerable = TiltInfo.GHOSTS.Select(g =>
            {
                var info = TiltInfo.Ghost(g);
                return new Container
                {
                    Size = new Vector2(298, 74),
                    Children = new Drawable[]
                    {
                        new TiltGhost(g) { Scale = new Vector2(0.72f), Anchor = Anchor.CentreLeft, Origin = Anchor.CentreLeft },
                        new FillFlowContainer
                        {
                            RelativeSizeAxes = Axes.X,
                            AutoSizeAxes = Axes.Y,
                            Anchor = Anchor.CentreLeft,
                            Origin = Anchor.CentreLeft,
                            Direction = FillDirection.Vertical,
                            Padding = new MarginPadding { Left = 72 },
                            Children = new Drawable[]
                            {
                                new OsuTextFlowContainer(t => t.Font = OsuFont.Default.With(size: 15, weight: FontWeight.Bold)) { RelativeSizeAxes = Axes.X, AutoSizeAxes = Axes.Y, Text = info.Title, Colour = info.Colour },
                                new OsuTextFlowContainer(t => t.Font = OsuFont.Default.With(size: 13)) { RelativeSizeAxes = Axes.X, AutoSizeAxes = Axes.Y, Text = info.Description },
                            }
                        },
                    }
                };
            }),
        };

        private Drawable createHeader() => new Container
        {
            RelativeSizeAxes = Axes.X,
            Height = 200,
            Children = new Drawable[]
            {
                avatar = new TiltAvatar(130) { Anchor = Anchor.BottomLeft, Origin = Anchor.BottomLeft, Margin = new MarginPadding { Bottom = 14 }, Fill = 0.55f },
                new FillFlowContainer
                {
                    RelativeSizeAxes = Axes.X,
                    AutoSizeAxes = Axes.Y,
                    Anchor = Anchor.CentreLeft,
                    Origin = Anchor.CentreLeft,
                    Direction = FillDirection.Vertical,
                    Padding = new MarginPadding { Left = 250 },
                    Spacing = new Vector2(8),
                    Children = new Drawable[]
                    {
                        new OsuSpriteText { Text = @"TSG!tilt", Font = OsuFont.TorusAlternate.With(size: 46, weight: FontWeight.Bold) },
                        new OsuSpriteText { Text = TsgText.Of(@"whoever loses their temper first, loses"), Font = OsuFont.Default.With(size: 18), Colour = colours.Content2 },
                        new FillFlowContainer
                        {
                            RelativeSizeAxes = Axes.X,
                            AutoSizeAxes = Axes.Y,
                            Direction = FillDirection.Horizontal,
                            Spacing = new Vector2(10),
                            Margin = new MarginPadding { Top = 6 },
                            Children = new Drawable[]
                            {
                                search = new RoundedButton { Width = 260, Height = 46, Text = TsgText.Of(@"Look for an opponent"), Action = toggleSearch },
                                withProgram = new RoundedButton { Width = 260, Height = 46, Text = TsgText.Of(@"Play with tsgsama"), BackgroundColour = Color4Extensions.FromHex(@"7a35b8"), Action = () => client.Join(true) },
                            }
                        },
                        searching = new OsuTextFlowContainer(t => t.Font = OsuFont.Default.With(size: 15)) { RelativeSizeAxes = Axes.X, AutoSizeAxes = Axes.Y },
                    }
                },
            }
        };

        private void toggleSearch()
        {
            if (state.Value.Waiting) client.Leave();
            else client.Join(false);
        }

        protected override void LoadComplete()
        {
            base.LoadComplete();

            avatar.User = api.LocalUser.Value;

            state.BindTo(client.State);
            state.BindValueChanged(s => update(s.NewValue), true);
            client.Refused += refused;
        }

        private void refused(LocalisableString why)
        {
            if (this.IsCurrentScreen()) notifications?.Post(new SimpleNotification { Text = why, Icon = ICON });
        }

        private void update(APIDuelState now)
        {
            search.Text = now.Waiting ? TsgText.Of(@"Stop looking") : TsgText.Of(@"Look for an opponent");
            withProgram.Enabled.Value = now.Program == @"free";

            searching.Text = now.Waiting
                ? now.Program switch
                {
                    @"free" => TsgText.Of(@"Looking for somebody. When nobody comes, tsgsama will in a moment."),
                    @"busy" => TsgText.Of(@"Looking for somebody. When nobody comes, tsgsama will after her duel. Stay on this screen."),
                    _ => TsgText.Of(@"Looking for somebody. Stay on this screen."),
                }
                : now.Program switch
                {
                    @"free" => string.Empty,
                    @"busy" => TsgText.Of(@"tsgsama is playing with somebody else. Look for an opponent and she will come when she is done."),
                    _ => TsgText.Of(@"tsgsama is not here right now."),
                };

            if (now.Duel != null && now.Duel.Phase != @"over" && this.IsCurrentScreen())
                this.Push(new TiltDuelScreen(now.Duel));
        }

        private void askAboutPlayer()
        {
            ranking.ShowSeason();

            var request = new GetDuelPlayerRequest();

            request.Success += player =>
            {
                var story = player.Story;
                int level = Math.Min(story.Wins / player.WinsForLevel, player.Limits.Count - 1);
                bool last = level == player.Limits.Count - 1;

                progressText.Text = string.Empty;

                if (player.CurrentSeason is APIDuelPlayer.Season season)
                    progressText.AddText(TsgText.Of(@"Season {0}, until {1:d MMMM yyyy}. ", season.Number, season.EndsAt.ToLocalTime().AddMinutes(-1)));

                progressText.AddText(TsgText.Of(@"Your level: maps around {0:0.0} stars, from your clean passes. With tsgsama: {1} wins, {2} losses.", player.Level, story.Wins, story.Losses));
                progressText.AddText(@" ");
                progressText.AddText(TsgText.Of(@"Nerves: {0}, title: {1}.", player.Nerves, TiltInfo.NervesTitle(player.Nerves)));
                progressText.AddText(@" ");
                progressText.AddText(last
                    ? TsgText.Of(@"You are on the last level, her limit is {0}.", player.Limits.LastOrDefault())
                    : TsgText.Of(@"Level {0}, her limit is {1}. Wins to the next one: {2}.", level + 1, player.Limits[level], player.WinsForLevel - story.Wins % player.WinsForLevel));

                ghosts.ChildrenEnumerable = story.Ghosts.Where(g => TiltInfo.GHOSTS.Contains(g.Key)).Select(g => new Container
                {
                    Size = new Vector2(76, 92),
                    Children = new Drawable[]
                    {
                        new TiltGhost(g.Key) { Scale = new Vector2(0.8f), Anchor = Anchor.TopCentre, Origin = Anchor.TopCentre },
                        new OsuSpriteText { Text = new string('*', g.Value), Font = OsuFont.Default.With(size: 20, weight: FontWeight.Bold), Anchor = Anchor.BottomCentre, Origin = Anchor.BottomCentre, Colour = TiltInfo.Ghost(g.Key).Colour },
                    }
                });
            };
            request.Failure += _ => progressText.Text = TsgText.Of(@"TSG did not answer. Come back here in a moment.");
            api.Queue(request);
        }

        #region Transitions

        public override void OnEntering(ScreenTransitionEvent e)
        {
            base.OnEntering(e);

            this.FadeIn();
            waves.Show();
            avatar.Delay(500).Schedule(() => avatar.Cheer());

            double delay = 300;

            foreach (var section in sections)
            {
                section.FadeOut().ScaleTo(0.94f).Delay(delay).FadeIn(500, Easing.OutQuint).ScaleTo(1, 700, Easing.OutQuint);
                delay += 90;
            }

            askAboutPlayer();
            client.Refresh();
        }

        public override void OnSuspending(ScreenTransitionEvent e)
        {
            base.OnSuspending(e);
            this.ScaleTo(1.1f, 250, Easing.InSine);
            this.FadeOut(250);
        }

        public override void OnResuming(ScreenTransitionEvent e)
        {
            base.OnResuming(e);
            this.FadeIn(250);
            this.ScaleTo(1, 250, Easing.OutSine);

            // away from the table
            if (client.Duel == null || client.Duel.Phase == @"over") client.Leave();
            askAboutPlayer();
            client.Refresh();
        }

        public override bool OnExiting(ScreenExitEvent e)
        {
            client.Refused -= refused;
            if (state.Value.Waiting) client.Leave();
            waves.Hide();
            this.Delay(WaveContainer.DISAPPEAR_DURATION).FadeOut();
            return base.OnExiting(e);
        }

        protected override void LogoExiting(OsuLogo logo)
        {
            base.LogoExiting(logo);
            logo.Delay(WaveContainer.DISAPPEAR_DURATION / 2).FadeOut();
        }

        #endregion

        private partial class TiltWaveContainer : WaveContainer
        {
            protected override bool StartHidden => true;

            public TiltWaveContainer()
            {
                FirstWaveColour = Color4Extensions.FromHex(@"c4467f");
                SecondWaveColour = Color4Extensions.FromHex(@"a33a78");
                ThirdWaveColour = Color4Extensions.FromHex(@"7a2f66");
                FourthWaveColour = Color4Extensions.FromHex(@"55254d");
            }
        }
    }
}
