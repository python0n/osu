// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using osu.Game.Beatmaps;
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
        [TestCase(CatchAssistType.Magnet, 1f, 380, true)]
        [TestCase(CatchAssistType.Magnet, 0.3f, 380, false)]
        [TestCase(CatchAssistType.Magnet, 0.3f, 315, true)]
        [TestCase(CatchAssistType.WidePlate, 1f, 330, true)]
        [TestCase(CatchAssistType.WidePlate, 0.3f, 330, false)]
        [TestCase(CatchAssistType.WidePlate, 1f, 380, false)]
        public void TestReach(CatchAssistType type, float power, float x, bool caught) => createTest(
            new CatchModCatchAssist { AssistType = { Value = type }, Power = { Value = power } },
            [fruit(0, x)],
            [],
            () => count(HitResult.Great) == (caught ? 1 : 0) && (!caught || frames.Any(f => Math.Abs(f.Position - x) < 43)));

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
