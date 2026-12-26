// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using osu.Framework.Allocation;
using osu.Framework.Extensions.IEnumerableExtensions;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Sprites;
using osu.Framework.Testing;
using osu.Game.Database;
using osu.Game.Graphics.UserInterface;
using osu.Game.Graphics.Containers;
using osu.Game.Graphics.UserInterfaceV2;
using osu.Game.Localisation;
using osu.Game.Online.API;
using osu.Game.Online.API.Requests;
using osu.Game.Online.API.Requests.Responses;
using osu.Game.Rulesets.UI;
using osu.Game.Screens.Training;

namespace osu.Game.Tests.Visual.Training
{
    public partial class TestSceneTrainingScreen : ScreenTestScene
    {
        [Cached]
        private readonly LegacyImportManager legacyImportManager = new LegacyImportManager();

        private readonly List<string> ticks = new List<string>();
        private readonly List<GetTrainingPracticeRequest> practice = new List<GetTrainingPracticeRequest>();
        private readonly List<GetTrainingPlanRequest> plans = new List<GetTrainingPlanRequest>();
        private int requests;

        [BackgroundDependencyLoader]
        private void load() => Add(legacyImportManager);

        [Test]
        public void TestProfile()
        {
            answer(new APITrainingProfile
            {
                Ready = true,
                Imported = 12,
                Profile = new APITrainingProfile.TrainingNumbers
                {
                    Plays = 1500,
                    RecentPlays = 150,
                    Numbers = new List<APITrainingProfile.Number>
                    {
                        new APITrainingProfile.Number { Key = @"short", Value = 11.4, Server = 3 },
                        new APITrainingProfile.Number { Key = @"spread", Value = 31.6, Server = 30.9 },
                        new APITrainingProfile.Number { Key = @"miss", Value = 4 },
                        new APITrainingProfile.Number { Key = @"ur", Value = 140.1, Server = 127.6 },
                    },
                    Tips = new List<APITrainingProfile.Tip>
                    {
                        new APITrainingProfile.Tip { Key = @"reach", Value = 11.4, Goal = 7.2 },
                        new APITrainingProfile.Tip { Key = @"something from a newer website" },
                    },
                },
            });
            AddUntilStep("number shown", () => shown(@"11.4%"));
            AddAssert("tip shown", () => shown(@"Reach the circle"));
            AddAssert("asked once", () => requests, () => Is.EqualTo(1));
        }

        [Test]
        public void TestNothingToSay()
        {
            answer(new APITrainingProfile { Ready = true, Profile = new APITrainingProfile.TrainingNumbers { Plays = 3 } });
            AddUntilStep("asked", () => requests > 0);
            AddAssert("no plan", () => !shown(@"Plan for today"));
        }

        [Test]
        public void TestWaitsForWebsite()
        {
            answer(new APITrainingProfile());
            AddUntilStep("asks again", () => requests > 1);
        }

        [Test]
        public void TestPlan()
        {
            answer(new APITrainingProfile
            {
                Ready = true,
                Profile = new APITrainingProfile.TrainingNumbers
                {
                    Plays = 1500,
                    RecentPlays = 150,
                    Numbers = new List<APITrainingProfile.Number> { new APITrainingProfile.Number { Key = @"short", Value = 11.4, Server = 3 } },
                    Tips = new List<APITrainingProfile.Tip>
                    {
                        new APITrainingProfile.Tip { Key = @"reach", Value = 11.4, Goal = 7.2 },
                        new APITrainingProfile.Tip { Key = @"misses", Value = 4, Goal = 2 },
                        new APITrainingProfile.Tip { Key = @"regular", Value = 1 },
                    },
                    Periods = new List<APITrainingProfile.Period>
                    {
                        new APITrainingProfile.Period { From = @"2024-07", To = @"2024-10", Short = 5.6 },
                        new APITrainingProfile.Period { From = @"2024-11", To = @"2026-12", Short = 12.1 },
                    },
                },
            }, new APITrainingPlan
            {
                Tasks = new List<APITrainingPlan.Task>
                {
                    new APITrainingPlan.Task { Key = @"reach", Unit = @"minutes", Goal = 10, Amount = 12 },
                    new APITrainingPlan.Task
                    {
                        Key = @"small", Unit = @"minutes", Goal = 15, Amount = 3, Stars = 4.5,
                        Maps = new List<APITrainingPlan.Map> { new APITrainingPlan.Map { ID = 1, SetID = 1, Artist = @"artist", Title = @"title", DifficultyName = @"hard", Stars = 4.5 } },
                    },
                },
            });
            AddUntilStep("two exercises can be ticked", () => Stack.ChildrenOfType<TrainingTick>().Count(), () => Is.EqualTo(2));
            AddAssert("three tips", () => Stack.ChildrenOfType<TrainingExercise>().Count(), () => Is.EqualTo(3));
            AddAssert("played enough of the first", () => Stack.ChildrenOfType<TrainingTick>().Select(t => t.Done.Value), () => Is.EqualTo(new[] { true, false }));
            AddUntilStep("map shown", () => shown(@"artist - title [hard]"));
            AddAssert("around its own stars", () => shown(@"Maps around 4.5 stars"));
            AddStep("other maps of small circles", () => press(@"small", @"Other maps"));
            AddAssert("only these change", () => plans.Last().Changes, () => Is.EquivalentTo(new Dictionary<string, (int, int)> { [@"small"] = (0, 1) }));
            AddStep("harder jumps", () => press(@"reach", @"Harder"));
            AddStep("other small circles again", () => press(@"small", @"Other maps"));
            AddAssert("each on its own", () => plans.Last().Changes, () => Is.EquivalentTo(new Dictionary<string, (int, int)> { [@"small"] = (0, 2), [@"reach"] = (1, 0) }));
            AddUntilStep("periods shown", () => shown(@"07.2024 - 10.2024"));
            AddAssert("plan not done", () => !shown(@"The plan is done. Now go and play what you like."));
            AddStep("tick all", () => Stack.ChildrenOfType<TrainingTick>().ForEach(t => t.TriggerClick()));
            AddAssert("only the second sent", () => ticks, () => Is.EqualTo(new[] { @"small True" }));
            AddUntilStep("plan done", () => shown(@"The plan is done. Now go and play what you like."));
            AddStep("take it back", () => Stack.ChildrenOfType<TrainingTick>().Last().TriggerClick());
            AddUntilStep("not done again", () => !shown(@"The plan is done. Now go and play what you like."));

            void press(string task, string text) => Stack.ChildrenOfType<TrainingExercise>().Single(e => e.Task?.Key == task)
                                                         .ChildrenOfType<RoundedButton>().Single(b => b.Text.ToString() == text).TriggerClick();
        }

        [Test]
        public void TestPractice()
        {
            answer(new APITrainingProfile { Ready = true });
            AddUntilStep("skills shown", () => Stack.ChildrenOfType<TrainingSkill>().Count(), () => Is.EqualTo(2));
            AddAssert("asked for levels only", () => practice.Single().Skill, () => Is.Null);
            AddAssert("weakest marked", () => shown(@"behind"));
            AddStep("choose speed", () => skill(@"speed").TriggerClick());
            AddUntilStep("maps shown", () => shown(@"artist - title [hard]") && shown(@"Around 190 BPM and 5.0 stars"));
            AddStep("faster", () => press(@"Faster"));
            AddAssert("asked for faster ones", () => (practice.Last().Skill, practice.Last().Harder), () => Is.EqualTo((@"speed", 1)));
            AddStep("Hard Rock", () => mod(@"HR").TriggerClick());
            AddStep("Double Time", () => mod(@"DT").TriggerClick());
            AddAssert("both, from the usual difficulty", () => $@"{string.Join(',', practice.Last().Mods)} {practice.Last().Harder}", () => Is.EqualTo(@"HR,DT 0"));
            AddStep("Easy", () => mod(@"EZ").TriggerClick());
            AddAssert("instead of Hard Rock", () => practice.Last().Mods, () => Is.EqualTo(new[] { @"DT", @"EZ" }));
            AddStep("choose jumps", () => skill(@"jumps").TriggerClick());
            AddUntilStep("harder, not faster", () => shown(@"Harder") && !shown(@"Faster"));
            AddStep("choose nothing", () => skill(@"jumps").TriggerClick());
            AddUntilStep("no maps", () => !shown(@"artist - title [hard]"));

            TrainingSkill skill(string key) => Stack.ChildrenOfType<TrainingSkill>().Single(s => s.Key == key);
            OsuClickableContainer mod(string acronym) => Stack.ChildrenOfType<ModSwitchSmall>().Single(s => s.ChildrenOfType<SpriteText>().Any(t => t.Text.ToString() == acronym)).FindClosestParent<OsuClickableContainer>()!;
            void press(string text) => Stack.ChildrenOfType<RoundedButton>().Single(b => b.Text.ToString() == text).TriggerClick();
        }

        [Test]
        public void TestPolishTexts()
        {
            var store = new ResourceManagerLocalisationStore(@"pl");

            foreach (string english in TsgText.Translated)
            {
                Assert.That(store.Get($@"{TsgText.NAMESPACE}:{english}"), Is.Not.Null.And.Not.Empty);
                Assert.That(new ResourceManagerLocalisationStore(@"en").Get($@"{TsgText.NAMESPACE}:{english}"), Is.Null);
            }
        }

        [Test]
        public void TestPlaycount()
        {
            Dictionary<string, int>? saved = null;
            PlaycountForm form = null!;
            string last = $@"{DateTime.Now:yyyy-MM}";

            answer(new APITrainingProfile { Ready = true, Playcounts = new Dictionary<string, int> { [@"2024-05"] = 300, [@"2025-01"] = 0 } });
            AddUntilStep("form loaded", () => Stack.ChildrenOfType<PlaycountForm>().SingleOrDefault()?.IsLoaded == true);
            AddStep("catch saving", () =>
            {
                form = Stack.ChildrenOfType<PlaycountForm>().Single();
                form.Save = plays => saved = plays;
            });
            AddUntilStep("a box for every month until now", () => form.ChildrenOfType<OsuNumberBox>().Count(),
                () => Is.EqualTo((DateTime.Now.Year - 2024) * 12 + DateTime.Now.Month - 4));
            AddStep("type into the last one", () => form.ChildrenOfType<OsuNumberBox>().Last().Text = @"12");
            AddStep("save", () => form.ChildrenOfType<RoundedButton>().Single().TriggerClick());
            AddAssert("empty months left out", () => saved, () => Is.EquivalentTo(new Dictionary<string, int> { [@"2024-05"] = 300, [@"2025-01"] = 0, [last] = 12 }));
            AddStep("answer does not remove what was typed", () => form.Fill(new Dictionary<string, int>()));
            AddAssert("still there", () => form.ChildrenOfType<OsuNumberBox>().Last().Text, () => Is.EqualTo(@"12"));
        }

        private bool shown(string text) => Stack.ChildrenOfType<SpriteText>().Any(t => t.Text.ToString() == text && visible(t));

        private static bool visible(Drawable? drawable) => drawable == null || (drawable.IsPresent && visible(drawable.Parent));

        private void answer(APITrainingProfile profile, APITrainingPlan? plan = null)
        {
            AddStep("set answer", () =>
            {
                requests = 0;
                ticks.Clear();
                practice.Clear();
                plans.Clear();
                ((DummyAPIAccess)API).HandleRequest = r =>
                {
                    if (r is GetTrainingPlanRequest planRequest)
                    {
                        plans.Add(planRequest);
                        planRequest.TriggerSuccess(plan ?? new APITrainingPlan());
                        return true;
                    }

                    if (r is GetTrainingPracticeRequest wanted)
                    {
                        practice.Add(wanted);
                        wanted.TriggerSuccess(new APITrainingPractice
                        {
                            Level = 5.4,
                            Weakest = @"jumps",
                            Skills = new List<APITrainingPractice.Skill>
                            {
                                new APITrainingPractice.Skill { Key = @"jumps", Level = 5, Plays = 30 },
                                new APITrainingPractice.Skill { Key = @"speed", Minutes = 4 },
                                new APITrainingPractice.Skill { Key = @"from a newer server" },
                            },
                            Chosen = wanted.Skill == null
                                ? null
                                : new APITrainingPractice.ChosenSkill
                                {
                                    Skill = wanted.Skill,
                                    Stars = 5,
                                    BPM = wanted.Skill == @"speed" ? 190 : null,
                                    Maps = new List<APITrainingPlan.Map> { new APITrainingPlan.Map { ID = 1, SetID = 1, Artist = @"artist", Title = @"title", DifficultyName = @"hard", Stars = 5 } },
                                },
                        });
                        return true;
                    }

                    if (r is PostTrainingTickRequest tick)
                    {
                        ticks.Add($@"{tick.Exercise} {tick.Done}");
                        tick.TriggerSuccess();
                        return true;
                    }

                    if (r is not GetTrainingProfileRequest request) return false;

                    requests++;
                    request.TriggerSuccess(profile);
                    return true;
                };
            });
            AddStep("open", () => LoadScreen(new TrainingScreen()));
        }
    }
}
