// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using System.Collections.Generic;
using System.Linq;
using osu.Framework.Allocation;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Containers;
using osu.Framework.Graphics.Cursor;
using osu.Framework.Graphics.Shapes;
using osu.Framework.Graphics.Sprites;
using osu.Framework.Screens;
using osu.Game.Beatmaps;
using osu.Game.Graphics;
using osu.Game.Graphics.Containers;
using osu.Game.Graphics.Sprites;
using osu.Game.Graphics.UserInterfaceV2;
using osu.Game.Localisation;
using osu.Game.Online.API;
using osu.Game.Online.API.Requests;
using osu.Game.Online.API.Requests.Responses;
using osu.Game.Overlays;
using osu.Game.Rulesets.Mods;
using osu.Game.Screens.Menu;
using osu.Game.Screens.Select;
using osuTK;

namespace osu.Game.Screens.Training
{
    /// <summary>
    /// TSG: what the replays of the player say about their osu!, and what to train today.
    /// The numbers come from the website, which shows the same under /training-center.
    /// </summary>
    public partial class TrainingScreen : OsuScreen
    {
        public static readonly IconUsage ICON = FontAwesome.Solid.Dumbbell;

        private const float width = 900;

        [Cached]
        private readonly OverlayColourProvider colours = new OverlayColourProvider(OverlayColourScheme.Blue);

        [Resolved]
        private IAPIProvider api { get; set; } = null!;

        [Resolved]
        private OsuGame? game { get; set; }

        [Resolved]
        private BeatmapManager beatmaps { get; set; } = null!;

        private TrainingWaveContainer waves = null!;
        private TrainingIcon icon = null!;
        private FillFlowContainer sections = null!;

        private TrainingSection planSection = null!;
        private TrainingPlan plan = null!;
        private OsuTextFlowContainer numbersText = null!;
        private FillFlowContainer numbers = null!;
        private OsuTextFlowContainer amount = null!;
        private TrainingSection practiceSection = null!;
        private TrainingPractice practice = null!;
        private TrainingSection periodsSection = null!;
        private Container periods = null!;
        private OsuTextFlowContainer steady = null!;
        private TrainingImport import = null!;
        private PlaycountForm playcounts = null!;

        private int questions;

        [BackgroundDependencyLoader]
        private void load()
        {
            InternalChild = waves = new TrainingWaveContainer
            {
                RelativeSizeAxes = Axes.Both,
                Children = new Drawable[]
                {
                    new Box { RelativeSizeAxes = Axes.Both, Colour = colours.Background5 },
                    new PopoverContainer
                    {
                        RelativeSizeAxes = Axes.Both,
                        Child = new OsuScrollContainer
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
                                Padding = new MarginPadding { Top = 30, Bottom = 100 },
                                Children = new Drawable[]
                                {
                                    createHeader(),
                                    new TrainingSection(TsgText.Of(@"What is this?"))
                                    {
                                        Child = TrainingSection.CreateText(TsgText.Of(
                                            @"The training center looks at your replays and counts how your cursor and fingers land on jumps and streams. Then it compares you with other players of TSG at the same cursor speed and makes a plan for today with maps. Only you can see it.")),
                                    },
                                    planSection = new TrainingSection(TsgText.Of(@"Plan for today"))
                                    {
                                        Alpha = 0,
                                        Child = plan = new TrainingPlan { PlayMap = map => play(map, Array.Empty<string>()) },
                                    },
                                    practiceSection = new TrainingSection(TsgText.Of(@"Practise what you want"))
                                    {
                                        Alpha = 0,
                                        Child = practice = new TrainingPractice { PlayMap = play, Answered = showPractice },
                                    },
                                    new TrainingSection(TsgText.Of(@"Your numbers"))
                                    {
                                        Children = new Drawable[]
                                        {
                                            numbersText = TrainingSection.CreateText(TsgText.Of(@"Asking the website...")),
                                            numbers = new FillFlowContainer
                                            {
                                                RelativeSizeAxes = Axes.X,
                                                AutoSizeAxes = Axes.Y,
                                                Direction = FillDirection.Full,
                                            },
                                            amount = TrainingSection.CreateText(string.Empty),
                                            new RoundedButton
                                            {
                                                Width = 260,
                                                Text = TsgText.Of(@"See everything on the website"),
                                                Action = () => game?.OpenUrlExternally($@"{api.Endpoints.WebsiteUrl}/training-center"),
                                            },
                                        }
                                    },
                                    periodsSection = new TrainingSection(TsgText.Of(@"How your aim changed"))
                                    {
                                        Alpha = 0,
                                        Children = new Drawable[]
                                        {
                                            TrainingSection.CreateText(TsgText.Of(@"The history is split where stopping short changed for longer than a month."), 15).With(t => t.Colour = colours.Content2),
                                            periods = new Container { RelativeSizeAxes = Axes.X, AutoSizeAxes = Axes.Y },
                                            steady = TrainingSection.CreateText(string.Empty),
                                        }
                                    },
                                    new TrainingSection(TsgText.Of(@"Where the numbers come from"))
                                    {
                                        Children = new Drawable[]
                                        {
                                            new TrainingStep(1, TsgText.Of(@"Play on TSG"),
                                                TsgText.Of(@"Every osu! map you pass on TSG counts by itself, from this client and from stable. Easy, Half Time, Relax and Autopilot do not count.")),
                                            new TrainingStep(2, TsgText.Of(@"Add what you played before"), TsgText.Of(
                                                    @"osu!stable keeps replays of the maps you passed in Data\r and Replays, also those from the official server. The game reads them here and sends only the numbers. The replays stay on your computer and nothing in your stable folder is changed."),
                                                import = new TrainingImport { Changed = () => askForProfile(true) }),
                                            new TrainingStep(3, TsgText.Of(@"Add your playcount from bancho"), TsgText.Of(
                                                    @"Replays show only passed maps, so they don't say how much you really play. Choose since when you play and type in the numbers from the Play History chart on your osu! profile. Empty months are left out."),
                                                playcounts = new PlaycountForm { Save = savePlaycounts }),
                                        }
                                    },
                                }
                            }
                        }
                    }
                }
            };
        }

        private Drawable createHeader() => new FillFlowContainer
        {
            Anchor = Anchor.TopCentre,
            Origin = Anchor.TopCentre,
            RelativeSizeAxes = Axes.X,
            AutoSizeAxes = Axes.Y,
            Direction = FillDirection.Horizontal,
            Spacing = new Vector2(16),
            Margin = new MarginPadding { Bottom = 6 },
            Children = new Drawable[]
            {
                // scaled from its centre without moving the title
                new Container { Size = new Vector2(64), Child = icon = new TrainingIcon { Anchor = Anchor.Centre, Origin = Anchor.Centre } },
                new FillFlowContainer
                {
                    AutoSizeAxes = Axes.Both,
                    Direction = FillDirection.Vertical,
                    Margin = new MarginPadding { Top = 6 },
                    Children = new Drawable[]
                    {
                        new OsuSpriteText { Text = TsgText.Of(@"Training center"), Font = OsuFont.TorusAlternate.With(size: 34) },
                        new OsuSpriteText { Text = TsgText.Of(@"what your replays say and what to do about it"), Font = OsuFont.Default.With(size: 16), Colour = colours.Content2 },
                    }
                }
            }
        };

        protected override void LoadComplete()
        {
            base.LoadComplete();
            askForProfile(true);
            practice.Refresh();
        }

        #region Transitions

        public override void OnEntering(ScreenTransitionEvent e)
        {
            base.OnEntering(e);

            this.FadeIn();
            waves.Show();

            using (BeginDelayedSequence(350))
                icon.Appear();

            // one panel after another, those which come later with their own fade
            double delay = 300;

            foreach (var section in sections)
            {
                if (section.Alpha == 0) continue;

                section.FadeOut().ScaleTo(0.94f).Delay(delay).FadeIn(500, Easing.OutQuint).ScaleTo(1, 700, Easing.OutQuint);
                delay += 90;
            }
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

            // the last play may still be on its way
            plan.Refresh();
            Scheduler.AddDelayed(plan.Refresh, 4000);
            Scheduler.AddDelayed(practice.Refresh, 4000);
        }

        public override bool OnExiting(ScreenExitEvent e)
        {
            waves.Hide();
            this.Delay(WaveContainer.DISAPPEAR_DURATION).FadeOut();

            return base.OnExiting(e);
        }

        protected override void LogoExiting(OsuLogo logo)
        {
            base.LogoExiting(logo);

            // the waves take longer to go away
            logo.Delay(WaveContainer.DISAPPEAR_DURATION / 2).FadeOut();
        }

        #endregion

        private void showPractice()
        {
            // hidden for as long as the server does not know it
            if (practiceSection.Alpha == 0) practiceSection.FadeIn(300);
        }

        private void play(APITrainingPlan.Map map, IReadOnlyList<string> mods)
        {
            if (!this.IsCurrentScreen()) return;

            if (beatmaps.QueryBeatmap(b => b.OnlineID == map.ID) is not BeatmapInfo info)
            {
                // the set is here in another version
                game?.ShowBeatmap(map.ID);
                return;
            }

            Ruleset.Value = info.Ruleset;
            Beatmap.Value = beatmaps.GetWorkingBeatmap(info);
            var ruleset = info.Ruleset.CreateInstance();
            Mods.Value = mods.Select(m => ruleset.CreateModFromAcronym(m)).OfType<Mod>().ToArray();
            this.Push(new SoloSongSelect());
        }

        private void savePlaycounts(Dictionary<string, int> plays)
        {
            var request = new PutTrainingPlaycountsRequest(plays);
            request.Success += () =>
            {
                playcounts.ShowStatus(TsgText.Of(@"Saved months: {0:N0}, plays: {1:N0}.", plays.Count, plays.Values.Sum()));
                askForProfile(true);
            };
            request.Failure += _ => playcounts.ShowStatus(TsgText.Of(@"TSG did not answer, nothing was saved. Try again."));
            api.Queue(request);
        }

        private void askForProfile(bool ask, int attempt = 0)
        {
            int question = ask ? ++questions : questions;
            var request = new GetTrainingProfileRequest(ask);

            request.Success += answer =>
            {
                if (question != questions) return;

                show(answer);

                // the website looks every few seconds; the first time it has all replays of the player to go through
                if (!answer.Ready && attempt < 100)
                    Scheduler.AddDelayed(() => { if (question == questions) askForProfile(false, attempt + 1); }, 3000);
            };
            request.Failure += _ =>
            {
                if (question == questions && numbers.Count == 0) numbersText.Text = TsgText.Of(@"TSG did not answer. Come back here in a moment.");
            };
            api.Queue(request);
        }

        private string shown = string.Empty;

        private void show(APITrainingProfile answer)
        {
            import.ShowImported(answer.Imported);
            playcounts.Fill(answer.Playcounts);

            var profile = answer.Profile;

            if (profile == null || profile.Numbers.Count == 0)
            {
                numbers.Clear();
                planSection.FadeOut(200);
                periodsSection.FadeOut(200);
                amount.Text = string.Empty;
                numbersText.Text = answer.Ready
                    ? TsgText.Of(@"There are too few plays with jumps to say anything yet. Play some more maps or add replays from stable below.")
                    : TsgText.Of(@"The website is counting your replays. The first time it can take a few minutes.");
                return;
            }

            numbersText.Text = TsgText.Of(@"From {0:N0} plays, the numbers from the last {1:N0}.", profile.Plays, profile.RecentPlays);

            if (answer.Imported > 0)
            {
                numbersText.AddText(@" ");
                numbersText.AddText(TsgText.Of(@"{0:N0} plays come from your computer.", answer.Imported));
            }

            if (!answer.Ready)
            {
                numbersText.AddText(@" ");
                numbersText.AddText(TsgText.Of(@"New plays are being added..."));
            }

            // the same answer comes again while the website is working, and the animations should not start over
            string current = string.Join(' ', profile.Numbers.Select(n => $@"{n.Key} {n.Value} {n.Server}").Append($@"{profile.Plays}").Concat(profile.Tips.Select(t => $@"{t.Key} {t.Value}")));
            if (current == shown) return;

            shown = current;

            numbers.ChildrenEnumerable = profile.Numbers.Select(n => new TrainingNumber(n));
            showAmount(profile.Amount);

            plan.Show(profile.Tips);
            planSection.FadeTo(profile.Tips.Count > 0 ? 1 : 0, 400, Easing.OutQuint);

            bool changed = profile.Periods.Count > 1;
            if (changed) periods.Child = new TrainingPeriods(profile.Periods);
            steady.Text = profile.Steady
                ? TsgText.Of(@"The spread stayed the same all the time and only how far you reach changed. So your hand is just as steady, the cursor only stops too early.")
                : default;
            periodsSection.FadeTo(changed ? 1 : 0, 400, Easing.OutQuint);
        }

        private void showAmount(APITrainingProfile.Amount? compared)
        {
            amount.Text = string.Empty;
            if (compared == null) return;

            amount.AddText(TsgText.Of(@"In months when you play more ({0:N0} plays on average) the cursor stops {1:0.#}% before the centre, and when you play less ({2:N0} plays), {3:0.#}%.",
                compared.More, compared.MoreShort, compared.Less, compared.LessShort));
            amount.AddText(@" ");
            amount.AddText(TsgText.Of(compared.Same ? @"The amount of playing alone does not seem to change your aim."
                : compared.MoreShort < compared.LessShort ? @"More playing goes together with better aim for you."
                : @"When you play more, your aim is worse. It may be tiredness, try shorter sessions."));
        }
    }
}
