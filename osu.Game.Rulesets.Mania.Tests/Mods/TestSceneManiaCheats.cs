// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using osu.Game.Rulesets.Mania.Beatmaps;
using osu.Game.Rulesets.Mania.Mods;
using osu.Game.Rulesets.Mania.Objects;
using osu.Game.Rulesets.Mania.UI;
using osu.Game.Rulesets.Mods;
using osu.Game.Rulesets.Scoring;
using osu.Game.Tests.Visual;

namespace osu.Game.Rulesets.Mania.Tests.Mods
{
    public partial class TestSceneManiaCheats : ModTestScene
    {
        private const double start = 2500;

        protected override Ruleset CreatePlayerRuleset() => new ManiaRuleset();

        private static Note note(double time, int column) => new Note { StartTime = start + time, Column = column };
        private static HoldNote hold(double time, int column, double length) => new HoldNote { StartTime = start + time, Column = column, Duration = length };

        /// <param name="objects">A map with 4 keys.</param>
        /// <param name="presses">When a key is pressed and for how long. Always the key of the first column, unless given.</param>
        /// <param name="expected">Whether the play went as it should, once it is over.</param>
        /// <param name="chords">Whether one key is enough for a chord.</param>
        private void createTest(ManiaHitObject[] objects, IEnumerable<(double time, double length)> presses, Func<bool> expected, bool chords = false)
        {
            CreateModTest(new ModTestData
            {
                Mod = new ManiaModRelaxCheat { WholeChords = { Value = chords } },
                Autoplay = false,
                CreateBeatmap = () => new ManiaBeatmap(new StageDefinition(4)) { HitObjects = objects.ToList(), BeatmapInfo = { Ruleset = new ManiaRuleset().RulesetInfo } },
                PassCondition = () => Player.ScoreProcessor.HasCompleted.Value && expected(),
            });
            AddStep("play", () => ((DrawableManiaRuleset)Player.DrawableRuleset).KeyBindingInputManager.Add(
                new TimedKeyPresser<ManiaAction>(presses.Select((p, i) => (start + p.time, i % 2 == 0 ? ManiaAction.Key1 : ManiaAction.Key2, p.length)))));
        }

        private int count(HitResult result) => Player.ScoreProcessor.Statistics.GetValueOrDefault(result);

        [Test]
        public void TestAnyKeyHitsAnyColumn() => createTest(
            [note(0, 0), note(150, 3), note(300, 1), note(450, 2), note(600, 2), note(750, 2)],
            Enumerable.Range(0, 6).Select(i => (i * 150d, 50d)),
            () => count(HitResult.Perfect) + count(HitResult.Great) == 6);

        [TestCase(false, 1)]
        [TestCase(true, 3)]
        public void TestChord(bool chords, int hit) => createTest(
            [note(0, 0), note(0, 2), note(1, 3)],
            [(0, 50)],
            () => count(HitResult.Perfect) + count(HitResult.Great) == hit && count(HitResult.Miss) == 3 - hit,
            chords);

        [Test]
        public void TestChordNoteByNote() => createTest(
            [note(0, 0), note(0, 2), note(0, 3)],
            [(-10, 60), (0, 60), (10, 60)],
            () => count(HitResult.Miss) == 0 && Player.ScoreProcessor.HighestCombo.Value == 3);

        [Test]
        public void TestHoldNoteWithAnyKey() => createTest(
            [hold(0, 3, 800), note(200, 0), note(400, 1), note(600, 0)],
            // the first key stays down for longer than it has to.
            [(0, 1000), (200, 50), (398, 0), (400, 50), (598, 0), (600, 50)],
            () => count(HitResult.Miss) == 0 && count(HitResult.ComboBreak) == 0 && count(HitResult.Perfect) + count(HitResult.Great) == 5);

        [Test]
        public void TestHoldNoteLetGo() => createTest(
            [hold(0, 3, 800)],
            [(0, 300)],
            () => count(HitResult.Miss) == 1 && count(HitResult.ComboBreak) == 1);

        // 16 notes at 1/4 of 200 BPM, all in one column, then one left out: those after it are still on time.
        [Test]
        public void TestJackAndSkippedNote() => createTest(
            Enumerable.Range(0, 16).Select(i => (ManiaHitObject)note(i * 75, 1)).Append(note(2000, 0)).Append(note(2090, 1)).Append(note(2180, 2)).ToArray(),
            Enumerable.Range(0, 16).Select(i => (i * 75d, 30d)).Append((2090, 40)).Append((2180, 40)),
            () => count(HitResult.Miss) == 1 && count(HitResult.Perfect) + count(HitResult.Great) == 18);

        [Test]
        public void TestSpamDoesNotMiss() => createTest(
            Enumerable.Range(0, 20).Select(i => (ManiaHitObject)note(i * 150, i * 7 % 4)).ToArray(),
            Enumerable.Range(0, 130).Select(i => (-300 + i * 29d, 15d)),
            () => count(HitResult.Miss) == 0 && Player.ScoreProcessor.HighestCombo.Value == 20);

        [Test]
        public void TestRemovers() => CreateModTest(new ModTestData
        {
            Mods = new Mod[] { new ManiaModHidden(), new ManiaModHiddenRemover(), new ManiaModFlashlightRemover(), new ManiaModTimewarp() },
            Autoplay = true,
            PassCondition = () => Player.DrawableRuleset.Mods.All(m => m is not ModHidden) && Player.GameplayState.Mods.OfType<ModHidden>().Any(),
        });
    }
}
