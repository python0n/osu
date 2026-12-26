// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using osu.Framework.Testing;
using osu.Game.Beatmaps;
using osu.Game.Beatmaps.ControlPoints;
using osu.Game.Rulesets.Catch.Mods;
using osu.Game.Rulesets.Catch.Objects;
using osu.Game.Rulesets.Catch.Replays;
using osu.Game.Rulesets.Catch.UI;
using osu.Game.Rulesets.Mods;
using osu.Game.Rulesets.Objects;
using osu.Game.Rulesets.Scoring;
using osu.Game.Tests.Visual;

namespace osu.Game.Rulesets.Catch.Tests.Mods
{
    public partial class TestSceneCatchCheats : ModTestScene
    {
        private const double start = 2500;

        protected override Ruleset CreatePlayerRuleset() => new CatchRuleset();

        private static Fruit fruit(double time, float x) => new Fruit { StartTime = start + time, X = x };

        private void createTest(Mod mod, CatchHitObject[] objects, IEnumerable<(double, CatchAction, double)> presses, Func<bool> expected)
        {
            CreateModTest(new ModTestData
            {
                Mod = mod,
                Autoplay = false,
                CreateBeatmap = () => new Beatmap
                {
                    HitObjects = objects.ToList<HitObject>(),
                    BeatmapInfo = { Ruleset = new CatchRuleset().RulesetInfo },
                    Difficulty = new BeatmapDifficulty { CircleSize = 5, ApproachRate = 5 },
                },
                PassCondition = () => Player.ScoreProcessor.HasCompleted.Value && expected(),
            });
            AddStep("play", () => ((DrawableCatchRuleset)Player.DrawableRuleset).KeyBindingInputManager.Add(
                new TimedKeyPresser<CatchAction>(presses.Select(p => (start + p.Item1, p.Item2, p.Item3)))));
        }

        private int count(HitResult result) => Player.ScoreProcessor.Statistics.GetValueOrDefault(result);
        private IEnumerable<CatchReplayFrame> frames => Player.Score.Replay.Frames.OfType<CatchReplayFrame>();

        // from the middle (256) to 480 in 300 ms: 224 pixels are too far to walk (150).
        [TestCase(true)]
        [TestCase(false)]
        public void TestDashWhenNeeded(bool autoDash) => createTest(
            autoDash ? new CatchModAutoDash() : new CatchModTimewarp(),
            [fruit(-300, 256), fruit(0, 470)],
            [(-300, CatchAction.MoveRight, 300)],
            () => count(HitResult.Great) == (autoDash ? 2 : 1) && frames.Any(f => f.Dashing) == autoDash);

        [Test]
        public void TestNoDashWhenNotNeeded() => createTest(
            new CatchModAutoDash(),
            [fruit(-600, 256), fruit(0, 400)],
            [(-600, CatchAction.MoveRight, 300)],
            () => count(HitResult.Great) == 2 && !frames.Any(f => f.Dashing));

        [Test]
        public void TestNoDashAwayFromFruit() => createTest(
            new CatchModAutoDash(),
            [fruit(-300, 256), fruit(0, 470)],
            [(-300, CatchAction.MoveLeft, 300)],
            () => count(HitResult.Great) == 1 && !frames.Any(f => f.Dashing));

        [Test]
        public void TestOwnDashStillWorks() => createTest(
            new CatchModAutoDash(),
            [fruit(0, 256)],
            [(-500, CatchAction.Dash, 100)],
            () => frames.Any(f => f.Dashing) && !frames.Last().Dashing);

        // holds the key for much too long, always.
        [TestCase(1f, true)]
        [TestCase(0.3f, true)]
        [TestCase(0f, false)]
        public void TestBrake(float power, bool caught) => createTest(
            new CatchModCatchAssist { AssistType = { Value = CatchAssistType.Brake }, Power = { Value = power } },
            [fruit(0, 330)],
            [(-500, CatchAction.MoveRight, 600)],
            () => count(HitResult.Great) == (caught ? 1 : 0));

        // does not move at all. The plate reaches 43 pixels to each side.
        [TestCase(CatchAssistType.Magnet, 1f, 330, false)]
        [TestCase(CatchAssistType.WidePlate, 1f, 330, true)]
        [TestCase(CatchAssistType.WidePlate, 0.3f, 330, false)]
        [TestCase(CatchAssistType.WidePlate, 1f, 380, false)]
        public void TestReach(CatchAssistType type, float power, float x, bool caught) => createTest(
            new CatchModCatchAssist { AssistType = { Value = type }, Power = { Value = power } },
            [fruit(0, x)],
            [],
            () => count(HitResult.Great) == (caught ? 1 : 0) && (!caught || frames.Any(f => Math.Abs(f.Position - x) < 43)));

        // goes the right way for 100 ms, which is only 50 pixels.
        [TestCase(1f, 380, true)]
        [TestCase(0f, 380, false)]
        [TestCase(1f, 132, false)]
        public void TestMagnetOnTheWay(float power, float x, bool caught) => createTest(
            new CatchModCatchAssist { AssistType = { Value = CatchAssistType.Magnet }, Power = { Value = power } },
            [fruit(0, x)],
            [(-400, CatchAction.MoveRight, 100)],
            () => count(HitResult.Great) == (caught ? 1 : 0));

        // 100 fruit on two sides, which can be caught only from the middle, and a key touched in the meantime.
        [TestCase(CatchAssistType.Magnet, 0.5f, true)]
        [TestCase(CatchAssistType.Brake, 0.5f, true)]
        [TestCase(CatchAssistType.Magnet, 0f, false)]
        public void TestWallOfFruit(CatchAssistType type, float power, bool caught) => createTest(
            new CatchModCatchAssist { AssistType = { Value = type }, Power = { Value = power } },
            Enumerable.Range(0, 100).Select(i => (CatchHitObject)fruit(i * 8, i % 2 == 0 ? 215 : 297)).ToArray(),
            [(300, CatchAction.MoveRight, 40)],
            () => count(HitResult.Great) == 100 == caught);

        // leaves the wall on purpose.
        [Test]
        public void TestLeavingTheWall() => createTest(
            new CatchModCatchAssist { AssistType = { Value = CatchAssistType.Magnet }, Power = { Value = 1f } },
            Enumerable.Range(0, 100).Select(i => (CatchHitObject)fruit(i * 8, i % 2 == 0 ? 215 : 297)).ToArray(),
            [(200, CatchAction.MoveRight, 500)],
            () => count(HitResult.Great) < 100);

        [Test]
        public void TestPlacesToStandIn()
        {
            CatchHitObject[] objects = [fruit(0, 200), fruit(10, 280), fruit(20, 200), fruit(600, 500), new Banana { StartTime = start + 100, X = 20 }];
            foreach (var h in objects)
                h.ApplyDefaults(new ControlPointInfo(), new BeatmapDifficulty { ApproachRate = 10 });
            var route = new CatchRoute(objects);

            // long before the fruit are on the screen.
            var stands = route.GetStands(256, start - 900, 2000, 45, 1).ToArray();
            Assert.That(stands, Has.Length.EqualTo(2));
            Assert.That(stands[0].From(240) == 0 && stands[0].From(230) != 0 && stands[0].ForMany);
            Assert.That(stands[1].From(500) == 0 && !stands[1].ForMany);

            // nothing on the way to the right until the last one, and it is far.
            Assert.That(route.GetNeededSpeed(240, 1, start + 30, 2000, 45, 45, 1), Is.EqualTo((500 - 240 - 45) / 570.0).Within(0.001));
            Assert.That(route.GetNeededSpeed(240, -1, start + 30, 2000, 45, 45, 1), Is.Zero);

            // the fruit on both sides come first.
            Assert.That(route.GetNeededSpeed(240, 1, start - 100, 2000, 45, 45, 1), Is.Zero);
        }

        [Test]
        public void TestGuide()
        {
            // a wall caught from one place, a fruit on the way to the next one, and back again after a break.
            CatchHitObject[] objects = [fruit(0, 215), fruit(20, 297), fruit(40, 215), fruit(300, 400), fruit(330, 480), fruit(2000, 100)];
            foreach (var h in objects)
                h.ApplyDefaults(new ControlPointInfo(), new BeatmapDifficulty { ApproachRate = 5 });
            var route = new CatchRoute(objects);
            var whole = route.GetWholeRoute(45);

            var steps = route.GetSteps(whole, 256, start - 100, 5000, 45, 1).ToArray();
            Assert.That(steps.Select(s => Math.Sign(s.Distance)), Is.EqualTo(new[] { 1, -1 }));
            Assert.That(steps[0].Start, Is.GreaterThanOrEqualTo(start + 40));
            Assert.That(steps[0].Place.From(440), Is.Zero);
            Assert.That(steps[1].End, Is.EqualTo(start + 2000));

            // nothing farther than asked for.
            Assert.That(route.GetSteps(whole, 256, start - 100, 100, 45, 1), Is.Empty);

            // somewhere else than expected.
            Assert.That(route.GetSteps(whole, 500, start - 100, 5000, 45, 1).First().Distance, Is.LessThan(0));
        }

        [Test]
        public void TestGuideMovesNothing() => createTest(
            new CatchModCatchGuide(),
            [fruit(0, 400)],
            [],
            () => count(HitResult.Great) == 0 && Player.ChildrenOfType<CatchModCatchGuide.GuideDisplay>().Any());

        [Test]
        public void TestApproachRateChanger() => CreateModTest(new ModTestData
        {
            Mods = new Mod[] { new CatchModDoubleTime(), new CatchModApproachRateChanger { ApproachRate = { Value = 5 } } },
            Autoplay = true,
            // AR5 is 1200 ms, also with Double Time.
            PassCondition = () => Player.DrawableRuleset.Objects.OfType<CatchHitObject>().All(h => Math.Abs(h.TimePreempt - 1800) < 2),
        });

        [Test]
        public void TestRemovers() => CreateModTest(new ModTestData
        {
            Mods = new Mod[] { new CatchModHidden(), new CatchModFlashlight(), new CatchModHiddenRemover(), new CatchModFlashlightRemover() },
            Autoplay = true,
            PassCondition = () => Player.DrawableRuleset.Mods.All(m => m is not (ModHidden or ModFlashlight)) && Player.GameplayState.Mods.OfType<ModHidden>().Any(),
        });
    }
}
