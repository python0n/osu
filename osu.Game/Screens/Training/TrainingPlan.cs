// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using System.Collections.Generic;
using System.Linq;
using osu.Framework.Allocation;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Containers;
using osu.Framework.Graphics.Shapes;
using osu.Framework.Graphics.Sprites;
using osu.Game.Graphics;
using osu.Game.Graphics.Sprites;
using osu.Game.Graphics.UserInterfaceV2;
using osu.Game.Localisation;
using osu.Game.Online.API;
using osu.Game.Online.API.Requests;
using osu.Game.Online.API.Requests.Responses;
using osu.Game.Overlays;
using osuTK;

namespace osu.Game.Screens.Training
{
    /// <summary>
    /// What to train today: the tips of the website, with a tick, the minutes played and maps for those which can be played.
    /// </summary>
    public partial class TrainingPlan : CompositeDrawable
    {
        public Action<APITrainingPlan.Map>? PlayMap;

        [Resolved]
        private IAPIProvider api { get; set; } = null!;

        [Resolved]
        private OsuColour osuColours { get; set; } = null!;

        private Container finished = null!;
        private Box flash = null!;
        private FillFlowContainer exercises = null!;
        private OsuSpriteText stars = null!;
        private Drawable buttons = null!;

        private IReadOnlyList<APITrainingProfile.Tip> tips = Array.Empty<APITrainingProfile.Tip>();
        private int harder;
        private int seed;
        private int question;

        public TrainingPlan()
        {
            RelativeSizeAxes = Axes.X;
            AutoSizeAxes = Axes.Y;
        }

        [BackgroundDependencyLoader]
        private void load(OverlayColourProvider colours)
        {
            var flow = TrainingSection.CreateFlow(14);
            flow.Children = new Drawable[]
            {
                TrainingSection.CreateText(TsgText.Of(@"Minutes count by themselves when you play maps of the right kind on TSG, not only those from the list. Played somewhere else? Click the circle to tick an exercise."), 15)
                               .With(t => t.Colour = colours.Content2),
                finished = new Container
                {
                    RelativeSizeAxes = Axes.X,
                    Height = 50,
                    Masking = true,
                    CornerRadius = 8,
                    Alpha = 0,
                    Children = new Drawable[]
                    {
                        new Box { RelativeSizeAxes = Axes.Both, Colour = osuColours.Green3 },
                        flash = new Box { RelativeSizeAxes = Axes.Both, Alpha = 0 },
                        new FillFlowContainer
                        {
                            AutoSizeAxes = Axes.Both,
                            Anchor = Anchor.Centre,
                            Origin = Anchor.Centre,
                            Spacing = new Vector2(10),
                            Children = new Drawable[]
                            {
                                new SpriteIcon { Icon = FontAwesome.Solid.Trophy, Size = new Vector2(20), Anchor = Anchor.CentreLeft, Origin = Anchor.CentreLeft },
                                new OsuSpriteText
                                {
                                    Text = TsgText.Of(@"The plan is done. Now go and play what you like."),
                                    Font = OsuFont.Default.With(size: 18, weight: FontWeight.Bold),
                                    Anchor = Anchor.CentreLeft,
                                    Origin = Anchor.CentreLeft,
                                },
                            }
                        },
                    }
                },
                exercises = TrainingSection.CreateFlow(18),
                buttons = new FillFlowContainer
                {
                    RelativeSizeAxes = Axes.X,
                    AutoSizeAxes = Axes.Y,
                    Spacing = new Vector2(10),
                    Alpha = 0,
                    Children = new Drawable[]
                    {
                        createButton(@"Easier", () => harder = Math.Max(-10, harder - 1)),
                        createButton(@"Harder", () => harder = Math.Min(10, harder + 1)),
                        createButton(@"Other maps", () => seed = (seed + 1) % 1_000_000),
                        stars = new OsuSpriteText { Font = OsuFont.Default.With(size: 15), Colour = colours.Content2, Margin = new MarginPadding { Top = 12, Left = 6 } },
                    }
                },
            };
            InternalChild = flow;
        }

        private Drawable createButton(string text, Action change) => new RoundedButton
        {
            Width = 150,
            Text = TsgText.Of(text),
            Action = () =>
            {
                change();
                Refresh();
            },
        };

        public void Show(IReadOnlyList<APITrainingProfile.Tip> newTips)
        {
            tips = newTips;

            // stays as it is until the maps come
            if (exercises.Count == 0) show(null);
            Refresh();
        }

        /// <summary>Asks how much is done and for maps.</summary>
        public void Refresh()
        {
            if (tips.Count == 0) return;

            int current = ++question;
            var request = new GetTrainingPlanRequest(harder, seed);
            request.Success += plan =>
            {
                if (current == question) show(plan);
            };
            api.Queue(request);
        }

        private void show(APITrainingPlan? plan)
        {
            var waiting = plan?.Tasks.ToDictionary(t => t.Key) ?? new Dictionary<string, APITrainingPlan.Task>();
            var shown = new List<TrainingExercise>();

            foreach (var tip in tips)
            {
                // two tips can lead to the same exercise
                string key = tip.Key == @"precision" || tip.Key == @"misses" ? @"small" : tip.Key;
                waiting.Remove(key, out var task);

                var exercise = new TrainingExercise(tip, task)
                {
                    PlayMap = map => PlayMap?.Invoke(map),
                    Ticked = done => tick(key, done),
                };
                if (exercise.Known) shown.Add(exercise);
            }

            exercises.Children = shown;
            buttons.FadeTo(plan?.Tasks.Count > 0 ? 1 : 0, 200);
            if (plan != null) stars.Text = TsgText.Of(@"Maps around {0:0.0} stars", plan.Stars);
            updateFinished();
        }

        private void updateFinished()
        {
            var tasks = exercises.OfType<TrainingExercise>().Where(e => e.Task != null).ToList();
            bool done = tasks.Count > 0 && tasks.All(e => e.Task!.Done);

            if (done && finished.Alpha == 0)
            {
                finished.FadeIn(300);
                flash.FadeTo(0.8f).FadeOut(1200, Easing.OutQuint);
            }
            else if (!done)
                finished.FadeOut(200);
        }

        private void tick(string key, bool done)
        {
            var request = new PostTrainingTickRequest(key, done);
            request.Failure += _ => Refresh();
            api.Queue(request);
            updateFinished();
        }
    }
}
