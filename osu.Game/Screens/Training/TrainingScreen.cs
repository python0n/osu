// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using System.Collections.Generic;
using System.Linq;
using osu.Framework.Allocation;
using osu.Framework.Extensions.Color4Extensions;
using osu.Framework.Extensions.LocalisationExtensions;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Containers;
using osu.Framework.Graphics.Cursor;
using osu.Framework.Graphics.Shapes;
using osu.Framework.Graphics.Sprites;
using osu.Framework.Screens;
using osu.Game.Database;
using osu.Game.Graphics;
using osu.Game.Graphics.Containers;
using osu.Game.Graphics.Sprites;
using osu.Game.Graphics.UserInterface;
using osu.Game.Graphics.UserInterfaceV2;
using osu.Game.Online.API;
using osu.Game.Online.API.Requests;
using osu.Game.Online.API.Requests.Responses;
using osu.Game.Overlays;
using osu.Game.Overlays.Dialog;
using osu.Game.Overlays.FirstRunSetup;
using osu.Game.Training;
using osuTK;
using static osu.Game.Training.TrainingImporter;

namespace osu.Game.Screens.Training
{
    /// <summary>
    /// TSG: what the replays of the player say about their osu!, and counting those which osu!(stable) has on this computer.
    /// The numbers come from the website, which shows the same under /training.
    /// </summary>
    public partial class TrainingScreen : OsuScreen
    {
        public static readonly IconUsage ICON = FontAwesome.Solid.Dumbbell;

        private const float width = 900;

        [Cached]
        private readonly OverlayColourProvider colours = new OverlayColourProvider(OverlayColourScheme.Purple);

        [Resolved]
        private IAPIProvider api { get; set; } = null!;

        [Resolved]
        private OsuGame? game { get; set; }

        [Resolved]
        private IDialogOverlay? dialogs { get; set; }

        [Resolved]
        private LegacyImportManager? stable { get; set; }

        private TrainingImporter importer = null!;

        private FillFlowContainer numbers = null!;
        private FillFlowContainer tips = null!;
        private Section tipsSection = null!;
        private OsuTextFlowContainer numbersText = null!;

        private OsuTextFlowContainer amount = null!;
        private PlaycountForm playcounts = null!;

        private FillFlowContainer names = null!;
        private OsuTextFlowContainer importText = null!;
        private RoundedButton importButton = null!;
        private RoundedButton removeButton = null!;
        private ProgressBar progress = null!;

        private readonly Dictionary<string, OsuCheckbox> checkboxes = new Dictionary<string, OsuCheckbox>();

        [BackgroundDependencyLoader]
        private void load()
        {
            InternalChildren = new Drawable[]
            {
                importer = new TrainingImporter(),
                new Box { RelativeSizeAxes = Axes.Both, Colour = colours.Background5.Opacity(0.85f) },
                new PopoverContainer
                {
                    RelativeSizeAxes = Axes.Both,
                    Child = new OsuScrollContainer
                    {
                        RelativeSizeAxes = Axes.Both,
                        Child = new FillFlowContainer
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
                                new Section(@"What is this?")
                                {
                                    Child = text(@"The training center looks at your replays and counts how your cursor and fingers land on jumps and streams: "
                                                 + @"whether you stop before the circle, how steady your hand is, how often you miss and up to which BPM you stream cleanly. "
                                                 + @"Then it compares you with other players of TSG at the same cursor speed and says what to train first. Only you can see it."),
                                },
                                new Section(@"Your numbers")
                                {
                                    Children = new Drawable[]
                                    {
                                        numbersText = text(@"Asking the website..."),
                                        numbers = new FillFlowContainer
                                        {
                                            RelativeSizeAxes = Axes.X,
                                            AutoSizeAxes = Axes.Y,
                                            Direction = FillDirection.Full,
                                        },
                                        amount = text(string.Empty),
                                        new RoundedButton
                                        {
                                            Width = 260,
                                            Text = @"See everything on the website",
                                            Action = () => game?.OpenUrlExternally($@"{api.Endpoints.WebsiteUrl}/training"),
                                        },
                                    }
                                },
                                tipsSection = new Section(@"What to train")
                                {
                                    Alpha = 0,
                                    Child = tips = flow(10),
                                },
                                new Section(@"How to start")
                                {
                                    Children = new Drawable[]
                                    {
                                        new Step(1, @"Play", @"Every osu! map you pass on TSG counts by itself, from this client and from stable. Easy, Half Time, Relax and Autopilot do not count."),
                                        new Step(2, @"Add what you played before", @"osu!stable keeps replays of the maps you passed in Data\r and Replays, also those from the official server. "
                                                                                   + @"The game reads them here and sends only the numbers. The replays stay on your computer and nothing in your stable folder is changed."),
                                        new Container
                                        {
                                            RelativeSizeAxes = Axes.X,
                                            AutoSizeAxes = Axes.Y,
                                            Padding = new MarginPadding { Left = Step.INDENT },
                                            Child = createImport(),
                                        },
                                        new Step(3, @"Add your playcount from bancho", @"Replays show only passed maps, so they don't say how much you really play. Choose since when you play and type in the numbers from the "
                                                                                       + @"Play History chart on your osu! profile. Then you can see here and on the website if you aim better when you play more. Empty months are left out."),
                                        new Container
                                        {
                                            RelativeSizeAxes = Axes.X,
                                            AutoSizeAxes = Axes.Y,
                                            Padding = new MarginPadding { Left = Step.INDENT },
                                            Child = playcounts = new PlaycountForm { Save = savePlaycounts },
                                        },
                                        new Step(4, @"Come back", @"Train what is on the list for a few weeks and look here again. New replays from stable can be added at any time, only the new ones are counted."),
                                    }
                                },
                            }
                        }
                    }
                }
            };
        }

        private Drawable createHeader() => new FillFlowContainer
        {
            AutoSizeAxes = Axes.Both,
            Direction = FillDirection.Horizontal,
            Spacing = new Vector2(16),
            Margin = new MarginPadding { Bottom = 6 },
            Children = new Drawable[]
            {
                new CircularContainer
                {
                    Size = new Vector2(56),
                    Masking = true,
                    Children = new Drawable[]
                    {
                        new Box { RelativeSizeAxes = Axes.Both, Colour = colours.Colour4 },
                        new SpriteIcon { Icon = ICON, Size = new Vector2(28), Anchor = Anchor.Centre, Origin = Anchor.Centre },
                    }
                },
                new FillFlowContainer
                {
                    AutoSizeAxes = Axes.Both,
                    Direction = FillDirection.Vertical,
                    Anchor = Anchor.CentreLeft,
                    Origin = Anchor.CentreLeft,
                    Children = new Drawable[]
                    {
                        new OsuSpriteText { Text = @"Training center", Font = OsuFont.TorusAlternate.With(size: 32) },
                        new OsuSpriteText { Text = @"what your replays say and what to do about it", Font = OsuFont.Default.With(size: 16), Colour = colours.Content2 },
                    }
                }
            }
        };

        private Drawable createImport() => new FillFlowContainer
        {
            RelativeSizeAxes = Axes.X,
            AutoSizeAxes = Axes.Y,
            Direction = FillDirection.Vertical,
            Spacing = new Vector2(10),
            Children = stable == null
                ? new Drawable[] { text(@"This works only on a computer with osu!stable.") }
                : new Drawable[]
                {
                    new ScreenImportFromStable.StableLocatorLabelledTextBox
                    {
                        Label = @"osu!stable folder",
                        PlaceholderText = @"Click to choose the folder",
                    },
                    importText = text(string.Empty),
                    names = flow(4),
                    progress = new ProgressBar(false)
                    {
                        RelativeSizeAxes = Axes.X,
                        Height = 8,
                        EndTime = 1,
                        FillColour = colours.Highlight1,
                        BackgroundColour = colours.Background3,
                        Alpha = 0,
                    },
                    new FillFlowContainer
                    {
                        RelativeSizeAxes = Axes.X,
                        AutoSizeAxes = Axes.Y,
                        Spacing = new Vector2(10),
                        Children = new Drawable[]
                        {
                            importButton = new RoundedButton { Width = 260 },
                            removeButton = new DangerousRoundedButton
                            {
                                Width = 260,
                                Text = @"Remove what I added",
                                TooltipText = @"Removes the numbers counted from your computer. Plays from TSG stay.",
                                Action = confirmRemoving,
                                Alpha = 0,
                            },
                        }
                    }
                }
        };

        protected override void LoadComplete()
        {
            base.LoadComplete();

            if (stable != null)
            {
                importer.State.BindValueChanged(s => updateImport(s.NewValue), true);
                importer.Progress.BindValueChanged(p => progress.CurrentTime = p.NewValue, true);
            }

            askForProfile(true);
        }

        #region Import

        private void updateImport(ImportState state)
        {
            bool working = state == ImportState.Looking || state == ImportState.Counting;
            progress.FadeTo(working ? 1 : 0, 200);

            if (state != ImportState.Found)
            {
                names.Clear();
                checkboxes.Clear();
            }

            importButton.Enabled.Value = true;
            importButton.Text = @"Look for replays";
            importButton.Action = look;

            switch (state)
            {
                case ImportState.Idle:
                    importText.Text = @"First the game only looks whose replays there are.";
                    break;

                case ImportState.Looking:
                    importText.Text = @"Looking through replays...";
                    importButton.Text = @"Stop";
                    importButton.Action = importer.Cancel;
                    break;

                case ImportState.Found:
                    showPlayers();
                    break;

                case ImportState.Counting:
                    importText.Text = @"Counting. It can take a few minutes. When you leave this screen it stops, and next time it goes on from the same place.";
                    importButton.Text = @"Stop";
                    importButton.Action = importer.Cancel;
                    break;

                case ImportState.Done:
                    importText.Text = describe(importer.Result);
                    askForProfile(true);
                    break;

                case ImportState.Failed:
                    importText.Text = @"It did not work: TSG did not answer or the folder can't be read. What was sent so far is saved, so you can just try again.";
                    break;
            }
        }

        private void showPlayers()
        {
            if (importer.Players.Count == 0)
            {
                importText.Text = @"There are no osu! replays that count here. Is it the right folder?";
                return;
            }

            importText.Text = @"The folder can have replays of other players too. Tick the names you have played under:";

            string own = api.LocalUser.Value.Username;
            string usual = importer.Players.Select(p => p.Name).FirstOrDefault(n => n.Equals(own, StringComparison.OrdinalIgnoreCase)) ?? importer.Players[0].Name;

            foreach (var player in importer.Players.OrderByDescending(p => p.Name == usual).Take(8))
            {
                var checkbox = new OsuCheckbox(false) { LabelText = $@"{player.Name} ({player.Plays:N0} plays)" };
                checkbox.Current.Value = player.Name == usual;
                checkbox.Current.BindValueChanged(_ => updateChosen());
                checkboxes[player.Name] = checkbox;
                names.Add(checkbox);
            }

            importButton.Action = count;
            updateChosen();

            void updateChosen()
            {
                int plays = importer.Players.Where(p => chosen.Contains(p.Name)).Sum(p => p.Plays);
                importButton.Text = $@"Count {plays:N0} plays";
                importButton.Enabled.Value = plays > 0;
            }
        }

        private string[] chosen => checkboxes.Where(c => c.Value.Current.Value).Select(c => c.Key).ToArray();

        private void look()
        {
            if (stable?.GetCurrentStableStorage() is { } storage)
                importer.Look(storage);
            else
                importText.Text = @"Choose the osu!stable folder first.";
        }

        private void count()
        {
            if (stable?.GetCurrentStableStorage() is { } storage)
                importer.Import(storage, chosen);
        }

        private static string describe(ImportResult result)
        {
            var parts = new List<string> { $@"Done. New plays in your numbers: {result.Saved:N0}." };
            if (result.OnServer > 0) parts.Add($@"Played on TSG, so already counted: {result.OnServer:N0}.");
            if (result.Before > 0) parts.Add($@"Added earlier: {result.Before:N0}.");
            if (result.NoBeatmap > 0) parts.Add($@"Without the beatmap on this computer: {result.NoBeatmap:N0}.");
            if (result.Unusable > 0) parts.Add($@"Too short or damaged: {result.Unusable:N0}.");
            return string.Join(' ', parts);
        }

        private void confirmRemoving() => dialogs?.Push(new DeleteConfirmationDialogForTraining(() =>
        {
            var request = new DeleteTrainingPlaysRequest();
            request.Success += () => askForProfile(true);
            request.Failure += _ => importText.Text = @"TSG did not answer, nothing was removed.";
            api.Queue(request);
        }));

        private partial class DeleteConfirmationDialogForTraining : DeletionDialog
        {
            public DeleteConfirmationDialogForTraining(Action remove)
            {
                HeaderText = @"Remove the plays counted from this computer?";
                BodyText = @"Plays from TSG stay, and your replays are not touched.";
                DangerousAction = remove;
            }
        }

        #endregion

        #region Profile

        private void savePlaycounts(Dictionary<string, int> plays)
        {
            var request = new PutTrainingPlaycountsRequest(plays);
            request.Success += () =>
            {
                playcounts.ShowStatus($@"Saved {plays.Count:N0} months, {plays.Values.Sum():N0} plays.");
                askForProfile(true);
            };
            request.Failure += _ => playcounts.ShowStatus(@"TSG did not answer, nothing was saved. Try again.");
            api.Queue(request);
        }

        private int questions;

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
                if (question == questions && numbers.Count == 0) numbersText.Text = @"TSG did not answer. Come back here in a moment.";
            };
            api.Queue(request);
        }

        private void show(APITrainingProfile answer)
        {
            removeButton?.FadeTo(answer.Imported > 0 ? 1 : 0, 200);

            playcounts.Fill(answer.Playcounts);

            var profile = answer.Profile;
            amount.Text = describe(profile?.Amount);

            if (profile == null || profile.Numbers.Count == 0)
            {
                numbers.Clear();
                tipsSection.Hide();
                numbersText.Text = answer.Ready
                    ? @"There are too few plays with jumps to say anything yet. Play some more maps or add replays from stable below."
                    : @"The website is counting your replays. The first time it can take a few minutes.";
                return;
            }

            numbersText.Text = $@"From {profile.Plays:N0} plays, the numbers from the last {profile.RecentPlays:N0}."
                               + (answer.Imported > 0 ? $@" {answer.Imported:N0} plays come from your computer." : string.Empty)
                               + (answer.Ready ? string.Empty : @" New plays are being added...");

            numbers.ChildrenEnumerable = profile.Numbers.Select(n => new NumberBox(n));
            tips.ChildrenEnumerable = profile.Tips.Select(t => new TipRow(t)).Where(t => t.Known);
            tipsSection.FadeTo(tips.Count > 0 ? 1 : 0, 200);
        }

        private static string describe(APITrainingProfile.Amount? amount)
        {
            if (amount == null) return string.Empty;

            string verdict = amount.Same ? @"The amount of playing alone does not seem to change your aim."
                : amount.MoreShort < amount.LessShort ? @"More playing goes together with better aim for you."
                : @"When you play more, your aim is worse. It may be tiredness, try shorter sessions.";

            return $@"In months when you play more ({amount.More:N0} tries on average) the cursor stops {format(amount.MoreShort)}% before the centre, "
                   + $@"and when you play less ({amount.Less:N0} tries), {format(amount.LessShort)}%. {verdict}";
        }

        private static string format(double value) => value.ToString(@"0.#");

        private partial class NumberBox : CompositeDrawable
        {
            private readonly APITrainingProfile.Number number;

            public NumberBox(APITrainingProfile.Number number)
            {
                this.number = number;
                RelativeSizeAxes = Axes.X;
                Width = 0.25f;
                AutoSizeAxes = Axes.Y;
            }

            [BackgroundDependencyLoader]
            private void load(OverlayColourProvider colours)
            {
                (string name, string unit, string description) = number.Key switch
                {
                    @"short" => (@"Stopping short", @"%", @"How far before the centre the cursor stops on jumps. The radius is 100%."),
                    @"spread" => (@"Spread", @"%", @"How widely your hits are spread. Less is a steadier hand."),
                    @"miss" => (@"Misses on jumps", @"%", @"How many notes on jumps end as a miss."),
                    @"ur" => (@"UR on jumps", string.Empty, @"How evenly you tap. Less is more even."),
                    _ => (number.Key, string.Empty, string.Empty),
                };

                InternalChild = new FillFlowContainer
                {
                    RelativeSizeAxes = Axes.X,
                    AutoSizeAxes = Axes.Y,
                    Direction = FillDirection.Vertical,
                    Padding = new MarginPadding { Right = 16 },
                    Children = new Drawable[]
                    {
                        new OsuSpriteText { Text = name, Font = OsuFont.Default.With(size: 14), Colour = colours.Content2 },
                        new OsuSpriteText { Text = format(number.Value) + unit, Font = OsuFont.Default.With(size: 32, weight: FontWeight.Bold) },
                        new OsuSpriteText
                        {
                            Text = number.Server == null ? string.Empty : $@"server: {format(number.Server.Value)}{unit}",
                            Font = OsuFont.Default.With(size: 14, weight: FontWeight.SemiBold),
                            Colour = colours.Highlight1,
                        },
                        new OsuTextFlowContainer(t => t.Font = OsuFont.Default.With(size: 13))
                        {
                            RelativeSizeAxes = Axes.X,
                            AutoSizeAxes = Axes.Y,
                            Margin = new MarginPadding { Top = 4 },
                            Colour = colours.Content2,
                            Text = description,
                        },
                    }
                };
            }
        }

        private partial class TipRow : CompositeDrawable
        {
            private readonly string title, reason, exercise;

            /// <summary>False for a tip from a newer website.</summary>
            public bool Known => title.Length > 0;

            public TipRow(APITrainingProfile.Tip tip)
            {
                string value = format(tip.Value), goal = format(tip.Goal);

                (title, reason, exercise) = tip.Key switch
                {
                    @"reach" => (@"Reach the circle", $@"The cursor stops {value}% of the radius before the centre. Goal: {goal}%.",
                        @"10 minutes of jump maps you can handle. Aim for the far edge of the circle instead of the centre."),
                    @"precision" => (@"Small circles", $@"The spread of your hits is {value}%, the rest of the server has {goal}%.",
                        @"15 minutes of maps with CS 4.5-5 or HR, easier than usual and without DT."),
                    @"misses" => (@"Small circles", $@"You miss {value}% of the notes in jumps, the rest of the server {goal}% at the same speed.",
                        @"15 minutes of maps with CS 4.5-5 or HR, easier than usual and without DT."),
                    @"stay" => (@"Stay on the map", $@"You leave {value}% of maps after one try. With one try you pass {format(tip.Once)}%, with 4-6 tries in a row {format(tip.More)}%. Only plays on TSG count here, because stable does not keep failed tries.",
                        @"Pick 4-5 maps for a week and give each at least 5 tries in a row. Come back to them in a day or two."),
                    @"regular" => (@"Play regularly", $@"In the last 4 weeks you had {value} sessions a week on average.",
                        @"Four short sessions a week are better than one long one."),
                    @"streams" => (@"Keep your streams", $@"You stream cleanly from {value} BPM down.",
                        @"10 minutes of streams at this speed are enough to keep the form."),
                    _ => (string.Empty, string.Empty, string.Empty),
                };

                RelativeSizeAxes = Axes.X;
                AutoSizeAxes = Axes.Y;
            }

            [BackgroundDependencyLoader]
            private void load(OverlayColourProvider colours)
            {
                InternalChildren = new Drawable[]
                {
                    new Box { Width = 3, RelativeSizeAxes = Axes.Y, Colour = colours.Highlight1 },
                    new FillFlowContainer
                    {
                        RelativeSizeAxes = Axes.X,
                        AutoSizeAxes = Axes.Y,
                        Direction = FillDirection.Vertical,
                        Padding = new MarginPadding { Left = 14 },
                        Spacing = new Vector2(2),
                        Children = new Drawable[]
                        {
                            new OsuSpriteText { Text = title, Font = OsuFont.Default.With(size: 17, weight: FontWeight.Bold) },
                            new OsuTextFlowContainer(t => t.Font = OsuFont.Default.With(size: 15)) { RelativeSizeAxes = Axes.X, AutoSizeAxes = Axes.Y, Text = reason },
                            new OsuTextFlowContainer(t => t.Font = OsuFont.Default.With(size: 15)) { RelativeSizeAxes = Axes.X, AutoSizeAxes = Axes.Y, Text = exercise, Colour = colours.Content2 },
                        }
                    }
                };
            }
        }

        #endregion

        private static FillFlowContainer flow(float spacing) => new FillFlowContainer
        {
            RelativeSizeAxes = Axes.X,
            AutoSizeAxes = Axes.Y,
            Direction = FillDirection.Vertical,
            Spacing = new Vector2(spacing),
        };

        private static OsuTextFlowContainer text(string content) => new OsuTextFlowContainer(t => t.Font = OsuFont.Default.With(size: 16))
        {
            RelativeSizeAxes = Axes.X,
            AutoSizeAxes = Axes.Y,
            Text = content,
        };

        private partial class Section : CompositeDrawable
        {
            private readonly FillFlowContainer content;

            public Drawable Child { set => content.Child = value; }

            public IReadOnlyList<Drawable> Children { set => content.Children = value; }

            private readonly string title;

            public Section(string title)
            {
                this.title = title;
                content = flow(12);
                RelativeSizeAxes = Axes.X;
                AutoSizeAxes = Axes.Y;
                Masking = true;
                CornerRadius = 10;
            }

            [BackgroundDependencyLoader]
            private void load(OverlayColourProvider colours)
            {
                InternalChildren = new Drawable[]
                {
                    new Box { RelativeSizeAxes = Axes.Both, Colour = colours.Background4 },
                    new FillFlowContainer
                    {
                        RelativeSizeAxes = Axes.X,
                        AutoSizeAxes = Axes.Y,
                        Direction = FillDirection.Vertical,
                        Spacing = new Vector2(10),
                        Padding = new MarginPadding(20),
                        Children = new Drawable[]
                        {
                            new OsuSpriteText { Text = title, Font = OsuFont.TorusAlternate.With(size: 20, weight: FontWeight.SemiBold), Colour = colours.Highlight1 },
                            content,
                        }
                    }
                };
            }
        }

        private partial class Step : CompositeDrawable
        {
            public const float INDENT = 44;

            private readonly int number;
            private readonly string title, description;

            public Step(int number, string title, string description)
            {
                this.number = number;
                this.title = title;
                this.description = description;
                RelativeSizeAxes = Axes.X;
                AutoSizeAxes = Axes.Y;
            }

            [BackgroundDependencyLoader]
            private void load(OverlayColourProvider colours)
            {
                InternalChildren = new Drawable[]
                {
                    new CircularContainer
                    {
                        Size = new Vector2(30),
                        Masking = true,
                        Children = new Drawable[]
                        {
                            new Box { RelativeSizeAxes = Axes.Both, Colour = colours.Background2 },
                            new OsuSpriteText { Text = number.ToString(), Font = OsuFont.Default.With(size: 17, weight: FontWeight.Bold), Anchor = Anchor.Centre, Origin = Anchor.Centre },
                        }
                    },
                    new FillFlowContainer
                    {
                        RelativeSizeAxes = Axes.X,
                        AutoSizeAxes = Axes.Y,
                        Direction = FillDirection.Vertical,
                        Padding = new MarginPadding { Left = INDENT, Top = 5 },
                        Spacing = new Vector2(2),
                        Children = new Drawable[]
                        {
                            new OsuSpriteText { Text = title, Font = OsuFont.Default.With(size: 17, weight: FontWeight.Bold) },
                            new OsuTextFlowContainer(t => t.Font = OsuFont.Default.With(size: 15)) { RelativeSizeAxes = Axes.X, AutoSizeAxes = Axes.Y, Text = description, Colour = colours.Content2 },
                        }
                    }
                };
            }
        }
    }
}
