// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using System.Collections.Generic;
using System.Linq;
using osu.Framework.Allocation;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Containers;
using osu.Game.Database;
using osu.Game.Graphics.Containers;
using osu.Game.Graphics.UserInterface;
using osu.Game.Graphics.UserInterfaceV2;
using osu.Game.Localisation;
using osu.Game.Online.API;
using osu.Game.Online.API.Requests;
using osu.Game.Overlays;
using osu.Game.Overlays.Dialog;
using osu.Game.Overlays.FirstRunSetup;
using osu.Game.Training;
using osuTK;
using static osu.Game.Training.TrainingImporter;

namespace osu.Game.Screens.Training
{
    /// <summary>
    /// Counting the replays osu!(stable) has on this computer.
    /// </summary>
    public partial class TrainingImport : CompositeDrawable
    {
        /// <summary>Called when the plays on the server have changed.</summary>
        public Action? Changed;

        [Resolved]
        private IAPIProvider api { get; set; } = null!;

        [Resolved]
        private IDialogOverlay? dialogs { get; set; }

        [Resolved]
        private LegacyImportManager? stable { get; set; }

        private TrainingImporter importer = null!;
        private FillFlowContainer names = null!;
        private OsuTextFlowContainer status = null!;
        private RoundedButton button = null!;
        private RoundedButton? removeButton;
        private ProgressBar progress = null!;

        private readonly Dictionary<string, OsuCheckbox> checkboxes = new Dictionary<string, OsuCheckbox>();

        public TrainingImport()
        {
            RelativeSizeAxes = Axes.X;
            AutoSizeAxes = Axes.Y;
        }

        [BackgroundDependencyLoader]
        private void load(OverlayColourProvider colours)
        {
            if (stable == null)
            {
                InternalChild = TrainingSection.CreateText(TsgText.Of(@"This works only on a computer with osu!stable."));
                return;
            }

            var flow = TrainingSection.CreateFlow(10);
            flow.Children = new Drawable[]
            {
                new ScreenImportFromStable.StableLocatorLabelledTextBox
                {
                    Label = TsgText.Of(@"osu!stable folder"),
                    PlaceholderText = TsgText.Of(@"Click to choose the folder"),
                },
                status = TrainingSection.CreateText(string.Empty),
                names = TrainingSection.CreateFlow(4),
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
                        button = new RoundedButton { Width = 260 },
                        removeButton = new DangerousRoundedButton
                        {
                            Width = 260,
                            Text = TsgText.Of(@"Remove what I added"),
                            TooltipText = TsgText.Of(@"Removes the numbers counted from your computer. Plays from TSG stay."),
                            Action = confirmRemoving,
                            Alpha = 0,
                        },
                    }
                }
            };
            InternalChildren = new Drawable[] { importer = new TrainingImporter(), flow };
        }

        protected override void LoadComplete()
        {
            base.LoadComplete();

            if (stable == null) return;

            importer.State.BindValueChanged(s => update(s.NewValue), true);
            importer.Progress.BindValueChanged(p => progress.CurrentTime = p.NewValue, true);
        }

        public void ShowImported(int plays) => removeButton?.FadeTo(plays > 0 ? 1 : 0, 200);

        private void update(ImportState state)
        {
            progress.FadeTo(state == ImportState.Looking || state == ImportState.Counting ? 1 : 0, 200);

            if (state != ImportState.Found)
            {
                names.Clear();
                checkboxes.Clear();
            }

            button.Enabled.Value = true;
            button.Text = TsgText.Of(@"Look for replays");
            button.Action = look;

            switch (state)
            {
                case ImportState.Idle:
                    status.Text = TsgText.Of(@"First the game only looks whose replays there are.");
                    break;

                case ImportState.Looking:
                    status.Text = TsgText.Of(@"Looking through replays...");
                    button.Text = TsgText.Of(@"Stop");
                    button.Action = importer.Cancel;
                    break;

                case ImportState.Found:
                    showPlayers();
                    break;

                case ImportState.Counting:
                    status.Text = TsgText.Of(@"Counting. It can take a few minutes. When you leave this screen it stops, and next time it goes on from the same place.");
                    button.Text = TsgText.Of(@"Stop");
                    button.Action = importer.Cancel;
                    break;

                case ImportState.Done:
                    showResult(importer.Result);
                    Changed?.Invoke();
                    break;

                case ImportState.Failed:
                    status.Text = TsgText.Of(@"It did not work: TSG did not answer or the folder can't be read. What was sent so far is saved, so you can just try again.");
                    break;
            }
        }

        private void showPlayers()
        {
            if (importer.Players.Count == 0)
            {
                status.Text = TsgText.Of(@"There are no osu! replays that count here. Is it the right folder?");
                return;
            }

            status.Text = TsgText.Of(@"The folder can have replays of other players too. Tick the names you have played under:");

            string own = api.LocalUser.Value.Username;
            string usual = importer.Players.Select(p => p.Name).FirstOrDefault(n => n.Equals(own, StringComparison.OrdinalIgnoreCase)) ?? importer.Players[0].Name;

            foreach (var player in importer.Players.OrderByDescending(p => p.Name == usual).Take(8))
            {
                var checkbox = new OsuCheckbox(false) { LabelText = TsgText.Of(@"{0} ({1:N0} plays)", player.Name, player.Plays) };
                checkbox.Current.Value = player.Name == usual;
                checkbox.Current.BindValueChanged(_ => updateChosen());
                checkboxes[player.Name] = checkbox;
                names.Add(checkbox);
            }

            button.Action = count;
            updateChosen();

            void updateChosen()
            {
                int plays = importer.Players.Where(p => chosen.Contains(p.Name)).Sum(p => p.Plays);
                button.Text = TsgText.Of(@"Count {0:N0} plays", plays);
                button.Enabled.Value = plays > 0;
            }
        }

        private string[] chosen => checkboxes.Where(c => c.Value.Current.Value).Select(c => c.Key).ToArray();

        private void look()
        {
            if (stable?.GetCurrentStableStorage() is { } storage)
                importer.Look(storage);
            else
                status.Text = TsgText.Of(@"Choose the osu!stable folder first.");
        }

        private void count()
        {
            if (stable?.GetCurrentStableStorage() is { } storage)
                importer.Import(storage, chosen);
        }

        private void showResult(ImportResult result)
        {
            status.Text = TsgText.Of(@"Done. New plays in your numbers: {0:N0}.", result.Saved);
            add(@"Played on TSG, so already counted: {0:N0}.", result.OnServer);
            add(@"Added earlier: {0:N0}.", result.Before);
            add(@"Without the beatmap on this computer: {0:N0}.", result.NoBeatmap);
            add(@"Too short or damaged: {0:N0}.", result.Unusable);

            void add(string text, int amount)
            {
                if (amount == 0) return;

                status.AddText(@" ");
                status.AddText(TsgText.Of(text, amount));
            }
        }

        private void confirmRemoving() => dialogs?.Push(new RemovalDialog(() =>
        {
            var request = new DeleteTrainingPlaysRequest();
            request.Success += () => Changed?.Invoke();
            request.Failure += _ => status.Text = TsgText.Of(@"TSG did not answer, nothing was removed.");
            api.Queue(request);
        }));

        private partial class RemovalDialog : DeletionDialog
        {
            public RemovalDialog(Action remove)
            {
                HeaderText = TsgText.Of(@"Remove the plays counted from this computer?");
                BodyText = TsgText.Of(@"Plays from TSG stay, and your replays are not touched.");
                DangerousAction = remove;
            }
        }
    }
}
