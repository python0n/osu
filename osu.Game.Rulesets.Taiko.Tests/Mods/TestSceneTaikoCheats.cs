// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using osu.Game.Beatmaps;
using osu.Game.Rulesets.Mods;
using osu.Game.Rulesets.Objects;
using osu.Game.Rulesets.Scoring;
using osu.Game.Rulesets.Taiko.Mods;
using osu.Game.Rulesets.Taiko.Objects;
using osu.Game.Rulesets.Taiko.Replays;
using osu.Game.Rulesets.Taiko.UI;
using osu.Game.Tests.Visual;

namespace osu.Game.Rulesets.Taiko.Tests.Mods
{
    public partial class TestSceneTaikoCheats : TaikoModTestScene
    {
        private const double start = 2500;

        private static Hit don(double time, bool strong = false) => new Hit { StartTime = start + time, Type = HitType.Centre, IsStrong = strong };
        private static Hit kat(double time, bool strong = false) => new Hit { StartTime = start + time, Type = HitType.Rim, IsStrong = strong };

        /// <param name="objects">The map.</param>
        /// <param name="presses">When <see cref="TaikoAction.LeftCentre"/>, the only key of the player, is pressed.</param>
        /// <param name="expected">Whether the play went as it should, once it is over.</param>
        private void createTest(HitObject[] objects, IEnumerable<double> presses, Func<bool> expected)
        {
            CreateModTest(new ModTestData
            {
                Mod = new TaikoModRelaxCheat(),
                Autoplay = false,
                CreateBeatmap = () => new Beatmap { HitObjects = objects.ToList(), BeatmapInfo = { Ruleset = new TaikoRuleset().RulesetInfo } },
                PassCondition = () => Player.ScoreProcessor.HasCompleted.Value && expected(),
            });
            AddStep("play", () => ((DrawableTaikoRuleset)Player.DrawableRuleset).KeyBindingInputManager.Add(
                new TimedKeyPresser<TaikoAction>(presses.Select(p => (start + p, TaikoAction.LeftCentre, 20d)))));
        }

        private int count(HitResult result) => Player.ScoreProcessor.Statistics.GetValueOrDefault(result);

        [Test]
        public void TestOneKeyForBothColours() => createTest(
            [don(0), kat(200), kat(400), don(600), kat(700), don(800)],
            [0, 200, 400, 600, 700, 800],
            () => count(HitResult.Great) == 6 && count(HitResult.Miss) == 0 && presses().SequenceEqual(new[] { "RC", "LR", "RR", "LC", "RR", "LC" }));

        [Test]
        public void TestStrongWithOneKey() => createTest(
            [don(0, true), kat(300, true)],
            [0, 300],
            () => count(HitResult.Great) == 2 && count(HitResult.LargeBonus) == 2);

        [Test]
        public void TestTimingIsOfThePlayer() => createTest(
            [don(0), kat(500)],
            [60, 500],
            () => count(HitResult.Ok) == 1 && count(HitResult.Great) == 1);

        [Test]
        public void TestNothingIsHitWithoutPressing() => createTest([don(0), kat(500)], [], () => count(HitResult.Miss) == 2);

        [Test]
        public void TestSpamDoesNotMiss() => createTest(
            Enumerable.Range(0, 20).Select(i => (HitObject)(i % 3 == 0 ? don(i * 150) : kat(i * 150))).ToArray(),
            Enumerable.Range(0, 120).Select(i => -300 + i * 31d),
            () => count(HitResult.Miss) == 0 && Player.ScoreProcessor.HighestCombo.Value == 20);

        // 1/4 at 200 BPM, big notes in between.
        [Test]
        public void TestFastStream() => createTest(
            Enumerable.Range(0, 32).Select(i => (HitObject)(i % 4 < 2 ? don(i * 75, i % 8 == 0) : kat(i * 75))).ToArray(),
            Enumerable.Range(0, 32).Select(i => i * 75d),
            () => count(HitResult.Miss) == 0 && count(HitResult.Great) == 32);

        [Test]
        public void TestLateKeyIsNotLostForNextNote() => createTest(
            [don(0), kat(90), don(600)],
            [90, 600],
            () => count(HitResult.Miss) == 1 && count(HitResult.Great) == 2);

        [Test]
        public void TestSwellAndDrumRoll() => createTest(
            [new Swell { StartTime = start, Duration = 1000, RequiredHits = 10 }, new DrumRoll { StartTime = start + 2000, Duration = 500 }, don(3000)],
            Enumerable.Range(0, 14).Select(i => i * 70d).Concat(Enumerable.Range(0, 50).Select(i => 1990 + i * 12d)).Append(3000),
            () => count(HitResult.LargeBonus) >= 1 && count(HitResult.SmallBonus) >= 3 && count(HitResult.Great) == 1);

        [TestCase(1, false)]
        [TestCase(2, false)]
        [TestCase(0.5, true)]
        public void TestScrollSpeed(double speed, bool keep) => CreateModTest(new ModTestData
        {
            Mods = new Mod[] { new TaikoModDoubleTime(), new TaikoModScrollSpeed { ScrollSpeed = { Value = speed }, KeepWithSpeed = { Value = keep } } },
            Autoplay = true,
            PassCondition = () => Math.Abs(((DrawableTaikoRuleset)Player.DrawableRuleset).ScrollSpeed - speed / (keep ? 1.5 : 1)) < 0.001,
        });

        [Test]
        public void TestRemovers() => CreateModTest(new ModTestData
        {
            Mods = new Mod[] { new TaikoModHidden(), new TaikoModFlashlight(), new TaikoModHiddenRemover(), new TaikoModFlashlightRemover() },
            Autoplay = true,
            PassCondition = () => Player.DrawableRuleset.Mods.All(m => m is not (ModHidden or ModFlashlight)) && Player.GameplayState.Mods.OfType<ModHidden>().Any(),
        });

        /// <summary>Keys pressed in the replay, without those from after the last note.</summary>
        private IEnumerable<string> presses()
        {
            var last = new List<TaikoAction>();

            foreach (var frame in Player.Score.Replay.Frames.OfType<TaikoReplayFrame>())
            {
                foreach (var action in frame.Actions.Except(last))
                    yield return string.Concat(action.ToString().Where(char.IsUpper));

                last = frame.Actions.ToList();
            }
        }
    }
}
