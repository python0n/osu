// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using osu.Framework.Allocation;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Sprites;
using osu.Framework.Testing;
using osu.Game.Database;
using osu.Game.Graphics.UserInterface;
using osu.Game.Graphics.UserInterfaceV2;
using osu.Game.Online.API;
using osu.Game.Online.API.Requests;
using osu.Game.Online.API.Requests.Responses;
using osu.Game.Screens.Training;

namespace osu.Game.Tests.Visual.Training
{
    public partial class TestSceneTrainingScreen : ScreenTestScene
    {
        [Cached]
        private readonly LegacyImportManager legacyImportManager = new LegacyImportManager();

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
            AddAssert("no tips", () => !shown(@"What to train"));
        }

        [Test]
        public void TestWaitsForWebsite()
        {
            answer(new APITrainingProfile());
            AddUntilStep("asks again", () => requests > 1);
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

        private bool shown(string text) => Stack.ChildrenOfType<SpriteText>().Any(t => t.Text == text && visible(t));

        private static bool visible(Drawable? drawable) => drawable == null || (drawable.IsPresent && visible(drawable.Parent));

        private void answer(APITrainingProfile profile)
        {
            AddStep("set answer", () =>
            {
                requests = 0;
                ((DummyAPIAccess)API).HandleRequest = r =>
                {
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
