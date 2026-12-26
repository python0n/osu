// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using System.Linq;
using osu.Framework.Allocation;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Containers;
using osu.Framework.Graphics.Shapes;
using osu.Framework.Localisation;
using osu.Game.Graphics;
using osu.Game.Graphics.Containers;
using osu.Game.Graphics.Sprites;
using osu.Game.Graphics.UserInterfaceV2;
using osu.Game.Localisation;
using osu.Game.Online.API.Requests.Responses;
using osu.Game.Overlays;
using osuTK;

namespace osu.Game.Screens.Training
{
    /// <summary>
    /// One tip: why, what to do about it, how much of it is done today and maps for it.
    /// </summary>
    public partial class TrainingExercise : CompositeDrawable
    {
        public Action<APITrainingPlan.Map>? PlayMap;
        public Action<bool>? Ticked;

        /// <summary>Asks for other maps of this exercise: how much harder, how many lists further.</summary>
        public Action<int, int>? Change;

        /// <summary>Null for a tip which is not an exercise, and until the plan comes.</summary>
        public readonly APITrainingPlan.Task? Task;

        /// <summary>False for a tip from a newer website.</summary>
        public bool Known => reason.Length > 0;

        private readonly LocalisableString title;
        private readonly LocalisableString[] reason;
        private readonly LocalisableString exercise;

        public TrainingExercise(APITrainingProfile.Tip tip, APITrainingPlan.Task? task)
        {
            Task = task;

            (title, exercise, reason) = tip.Key switch
            {
                @"reach" => (TsgText.Of(@"Reach the circle"),
                    TsgText.Of(@"10 minutes of jump maps you can handle. Aim for the far edge of the circle instead of the centre."),
                    new[] { TsgText.Of(@"The cursor stops {0:0.#}% of the radius before the centre. Goal: {1:0.#}%.", tip.Value, tip.Goal) }),
                @"precision" => (TsgText.Of(@"Small circles"),
                    TsgText.Of(@"15 minutes of maps with CS 4.5-5 or HR, easier than usual and without DT."),
                    new[] { TsgText.Of(@"The spread of your hits is {0:0.#}%, the rest of the server has {1:0.#}%.", tip.Value, tip.Goal) }),
                @"misses" => (TsgText.Of(@"Small circles"),
                    TsgText.Of(@"15 minutes of maps with CS 4.5-5 or HR, easier than usual and without DT."),
                    new[] { TsgText.Of(@"You miss {0:0.#}% of the notes in jumps, the rest of the server {1:0.#}% at the same speed.", tip.Value, tip.Goal) }),
                @"stay" => (TsgText.Of(@"Stay on the map"),
                    TsgText.Of(@"Give one map at least 5 tries. Here are some you left after a try or two. Come back to it tomorrow or the day after."),
                    new[] { TsgText.Of(@"You leave {0:0}% of maps after one try. With one try you pass {1:0}%, with 4-6 tries in a row {2:0}%. Only plays on TSG count here, because stable does not keep failed tries.", tip.Value, tip.Once, tip.More) }),
                @"regular" => (TsgText.Of(@"Play regularly"),
                    TsgText.Of(@"Four short sessions a week are better than one long one."),
                    new[] { TsgText.Of(@"In the last 4 weeks you had {0:0.#} sessions a week on average.", tip.Value) }),
                @"streams" => (TsgText.Of(@"Keep your streams"),
                    TsgText.Of(@"10 minutes of streams at this speed are enough to keep the form."),
                    new[] { TsgText.Of(@"You stream cleanly up to {0:0} BPM.", tip.Value) }),
                _ => (default, default, Array.Empty<LocalisableString>()),
            };

            if (tip.Best != null && Known)
                reason = reason.Append(TsgText.Of(@"Your best period was {0} - {1}: {2:0.#}%.", TrainingPeriods.Month(tip.Best.From), TrainingPeriods.Month(tip.Best.To), tip.Best.Short)).ToArray();

            RelativeSizeAxes = Axes.X;
            AutoSizeAxes = Axes.Y;
        }

        [BackgroundDependencyLoader]
        private void load(OverlayColourProvider colours)
        {
            OsuTextFlowContainer why;

            var flow = new FillFlowContainer
            {
                RelativeSizeAxes = Axes.X,
                AutoSizeAxes = Axes.Y,
                Direction = FillDirection.Vertical,
                Padding = new MarginPadding { Left = 48 },
                Spacing = new Vector2(3),
                Children = new Drawable[]
                {
                    new Container
                    {
                        RelativeSizeAxes = Axes.X,
                        AutoSizeAxes = Axes.Y,
                        Children = new Drawable[]
                        {
                            new OsuSpriteText { Text = title, Font = OsuFont.Default.With(size: 18, weight: FontWeight.Bold) },
                            new OsuSpriteText
                            {
                                Text = Task == null ? default : TsgText.Of(Task.Unit == @"tries" ? @"{0} / {1} tries on one map" : @"{0} / {1} min", Task.Amount, Task.Goal),
                                Font = OsuFont.Default.With(size: 15, weight: FontWeight.SemiBold),
                                Colour = colours.Highlight1,
                                Anchor = Anchor.TopRight,
                                Origin = Anchor.TopRight,
                            },
                        }
                    },
                    TrainingSection.CreateText(exercise, 16),
                    why = TrainingSection.CreateText(string.Empty, 14).With(t => t.Colour = colours.Content2),
                }
            };

            for (int i = 0; i < reason.Length; i++)
            {
                if (i > 0) why.AddText(@" ");
                why.AddText(reason[i]);
            }

            InternalChild = flow;

            if (Task == null)
            {
                AddInternal(new Circle { Size = new Vector2(10), Position = new Vector2(12, 7), Colour = colours.Highlight1 });
                return;
            }

            Box bar;
            flow.Add(new Container
            {
                RelativeSizeAxes = Axes.X,
                Height = 5,
                Margin = new MarginPadding { Top = 4, Bottom = 4 },
                Masking = true,
                CornerRadius = 2.5f,
                Children = new Drawable[]
                {
                    new Box { RelativeSizeAxes = Axes.Both, Colour = colours.Background2 },
                    bar = new Box { RelativeSizeAxes = Axes.Both, Width = 0, Colour = colours.Highlight1 },
                }
            });
            bar.OnLoadComplete += _ => bar.Delay(200).ResizeWidthTo(Math.Clamp((float)Task.Amount / Math.Max(1, Task.Goal), 0, 1), 800, Easing.OutQuint);

            var maps = TrainingSection.CreateFlow(4);
            if (Task.Maps.Count > 0)
                maps.ChildrenEnumerable = Task.Maps.Select(m => new TrainingMapRow(m, map => PlayMap?.Invoke(map)));
            else
                maps.Child = TrainingSection.CreateText(TsgText.Of(@"There are no fitting maps right now. Try easier or harder ones."), 14);
            flow.Add(maps);
            flow.Add(createButtons(colours));

            TrainingTick tick;
            AddInternal(tick = new TrainingTick { Removable = Task.Amount < Task.Goal });
            tick.Done.Value = Task.Done;
            tick.Action = () =>
            {
                if (tick.Done.Value && !tick.Removable) return;

                tick.Done.Toggle();
                Task.Ticked = tick.Done.Value;
                Ticked?.Invoke(tick.Done.Value);
            };
        }

        private Drawable createButtons(OverlayColourProvider colours)
        {
            bool speed = Task!.BPM != null;

            return new FillFlowContainer
            {
                RelativeSizeAxes = Axes.X,
                AutoSizeAxes = Axes.Y,
                Spacing = new Vector2(8),
                Margin = new MarginPadding { Top = 4 },
                Children = new Drawable[]
                {
                    button(speed ? @"Slower" : @"Easier", -1, 0),
                    button(speed ? @"Faster" : @"Harder", 1, 0),
                    button(@"Other maps", 0, 1),
                    new OsuSpriteText
                    {
                        Text = Task.BPM is int bpm ? TsgText.Of(@"Around {0} BPM and {1:0.0} stars", bpm, Task.Stars) : TsgText.Of(@"Maps around {0:0.0} stars", Task.Stars),
                        Font = OsuFont.Default.With(size: 14),
                        Colour = colours.Content2,
                        Margin = new MarginPadding { Top = 8, Left = 6 },
                    },
                }
            };

            RoundedButton button(string text, int harder, int next) => new RoundedButton
            {
                Width = 120,
                Height = 30,
                Text = TsgText.Of(text),
                Action = () => Change?.Invoke(harder, next),
            };
        }
    }
}
