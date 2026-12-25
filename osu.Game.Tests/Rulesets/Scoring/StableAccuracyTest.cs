// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json;
using NUnit.Framework;
using osu.Game.Beatmaps;
using osu.Game.Online.API;
using osu.Game.Rulesets;
using osu.Game.Rulesets.Catch;
using osu.Game.Rulesets.Mania;
using osu.Game.Rulesets.Mods;
using osu.Game.Rulesets.Osu;
using osu.Game.Rulesets.Osu.Mods;
using osu.Game.Rulesets.Scoring;
using osu.Game.Rulesets.Scoring.Legacy;
using osu.Game.Rulesets.Taiko;
using osu.Game.Scoring;

namespace osu.Game.Tests.Rulesets.Scoring
{
    /// <summary>
    /// TSG: accuracy, grade and pp during a play have to be those which the server saves.
    /// </summary>
    [TestFixture]
    public class StableAccuracyTest
    {
        // accuracy and grade as counted by the server for the same hits
        [TestCase(0, 1582, 241, 13, 29, 0.89249, ScoreRank.B)]
        [TestCase(0, 100, 0, 0, 0, 1, ScoreRank.X)]
        [TestCase(0, 95, 5, 0, 0, 0.96667, ScoreRank.S)]
        [TestCase(0, 95, 4, 0, 1, 0.96333, ScoreRank.A)]
        [TestCase(0, 85, 15, 0, 0, 0.9, ScoreRank.A)]
        [TestCase(0, 95, 2, 3, 0, 0.96167, ScoreRank.A)]
        [TestCase(0, 65, 35, 0, 0, 0.76667, ScoreRank.C)]
        [TestCase(1, 90, 10, 0, 0, 0.95, ScoreRank.A)]
        public void TestAccuracyAndGrade(int rulesetId, int great, int ok, int meh, int miss, double accuracy, ScoreRank rank)
        {
            var counter = create(rulesetId);
            counter.UpdateAccuracy(new Dictionary<HitResult, int>
            {
                [HitResult.Great] = great,
                [HitResult.Ok] = ok,
                [HitResult.Meh] = meh,
                [HitResult.Miss] = miss,
                // parts of sliders do not count
                [HitResult.SliderTailHit] = 10,
                [HitResult.LargeTickMiss] = 5,
            }, new Dictionary<HitResult, int> { [HitResult.Great] = great + ok + meh + miss, [HitResult.SliderTailHit] = 20 });

            Assert.That(counter.Accuracy.Value, Is.EqualTo(accuracy).Within(0.00001));
            Assert.That(counter.Rank.Value, Is.EqualTo(rank));
            Assert.That(counter.MinimumAccuracy.Value, Is.EqualTo(accuracy).Within(0.00001));
            Assert.That(counter.MaximumAccuracy.Value, Is.EqualTo(accuracy).Within(0.00001));
        }

        /// <summary>The circle on the results screen has to point at the grade which is written inside of it.</summary>
        [Test]
        public void TestAccuracyIsWithinItsGrade([Values(0, 1)] int rulesetId)
        {
            var random = new Random(1);

            for (int i = 0; i < 20000; i++)
            {
                double quality = random.NextDouble();
                int great = random.Next(1, 2000), ok = random.Next((int)(great * quality) + 2), meh = rulesetId == 0 ? random.Next(ok / 4 + 1) : 0;
                int miss = random.Next(2) == 0 ? 0 : random.Next(ok / 2 + 2);
                var results = new Dictionary<HitResult, int> { [HitResult.Great] = great, [HitResult.Ok] = ok, [HitResult.Meh] = meh, [HitResult.Miss] = miss };

                var counter = create(rulesetId);
                counter.UpdateAccuracy(results, new Dictionary<HitResult, int> { [HitResult.Great] = great + ok + meh + miss });

                if (counter.Rank.Value == ScoreRank.X)
                    continue;

                (double c, double b, double a, double s) = StableScoreCounter.AccuracyCutoffs(rulesetId, results);
                double accuracy = counter.Accuracy.Value;
                var pointed = accuracy >= s ? ScoreRank.S : accuracy >= a ? ScoreRank.A : accuracy >= b ? ScoreRank.B : accuracy >= c ? ScoreRank.C : ScoreRank.D;

                Assert.That(c < b && b < a && a < s && s < 0.985, $"{great}/{ok}/{meh}/{miss}: {c} {b} {a} {s}");

                // an S lost to misses or 50s has its own animation
                if (pointed != ScoreRank.S || counter.Rank.Value != ScoreRank.A)
                    Assert.That(pointed, Is.EqualTo(counter.Rank.Value), $"{great}/{ok}/{meh}/{miss}, {accuracy}");
            }
        }

        [Test]
        public void TestCatchAndMania()
        {
            var fruits = create(2);
            fruits.UpdateAccuracy(new Dictionary<HitResult, int>
            {
                [HitResult.Great] = 90,
                [HitResult.LargeTickHit] = 5,
                [HitResult.SmallTickHit] = 2,
                [HitResult.SmallTickMiss] = 2,
                [HitResult.Miss] = 1,
            }, new Dictionary<HitResult, int>());
            Assert.That(fruits.Accuracy.Value, Is.EqualTo(0.97).Within(0.00001));
            Assert.That(fruits.Rank.Value, Is.EqualTo(ScoreRank.A));

            var keys = create(3);
            keys.UpdateAccuracy(new Dictionary<HitResult, int>
            {
                [HitResult.Perfect] = 50,
                [HitResult.Great] = 40,
                [HitResult.Good] = 6,
                [HitResult.Ok] = 3,
                [HitResult.Meh] = 1,
            }, new Dictionary<HitResult, int>());
            Assert.That(keys.Accuracy.Value, Is.EqualTo((90 * 300 + 6 * 200 + 300 + 50) / 30000d).Within(0.00001));
            Assert.That(keys.Rank.Value, Is.EqualTo(ScoreRank.S));
        }

        [Test]
        public void TestStartFailAndRetry()
        {
            var counter = create(0, new OsuModHidden());
            var none = new Dictionary<HitResult, int>();
            var whole = new Dictionary<HitResult, int> { [HitResult.Great] = 10 };

            counter.UpdateAccuracy(none, whole);
            Assert.That((counter.Accuracy.Value, counter.Rank.Value), Is.EqualTo((1d, ScoreRank.XH)));
            Assert.That((counter.MinimumAccuracy.Value, counter.MaximumAccuracy.Value), Is.EqualTo((0d, 1d)));

            counter.Fail();
            counter.UpdateAccuracy(new Dictionary<HitResult, int> { [HitResult.Miss] = 1 }, whole);
            Assert.That(counter.Rank.Value, Is.EqualTo(ScoreRank.F));

            counter.Reset();
            Assert.That(counter.Rank.Value, Is.EqualTo(ScoreRank.XH));
        }

        /// <summary>Plays from the server. TSG_PP_CASES is a file with lines: path;mode;speed;mods;combo;geki;300;katu;100;50;miss;pp</summary>
        [Test]
        public void TestPerformanceLikeOnServer()
        {
            string? file = Environment.GetEnvironmentVariable("TSG_PP_CASES");
            if (file == null)
                Assert.Ignore("no plays to compare with");

            var wrong = new List<string>();
            int compared = 0;

            foreach (string[] c in File.ReadAllLines(file!).Select(l => l.Split(';')))
            {
                var ruleset = rulesetOf(int.Parse(c[1]));
                var mods = c[3].Split(' ', StringSplitOptions.RemoveEmptyEntries).Select(m => ruleset.CreateModFromAcronym(m)!).ToArray();
                if (c[2] != "" && mods.OfType<ModRateAdjust>().FirstOrDefault() is ModRateAdjust rate)
                    rate.SpeedChange.Value = double.Parse(c[2], System.Globalization.CultureInfo.InvariantCulture);

                using var performance = ServerPerformance.Create(ruleset, mods, () => File.ReadAllBytes(c[0]));
                uint[] n = c[4..11].Select(uint.Parse).ToArray();
                double? pp = performance.Count(new ServerPerformance.Hits { Combo = n[0], Geki = n[1], Great = n[2], Katu = n[3], Ok = n[4], Meh = n[5], Miss = n[6] });
                double expected = double.Parse(c[11], System.Globalization.CultureInfo.InvariantCulture);
                compared++;
                if (pp == null || Math.Abs(pp.Value - expected) > 0.01)
                    wrong.Add($"{string.Join(';', c)} -> {pp}");
            }

            TestContext.Out.WriteLine($"compared {compared}, different {wrong.Count}\n{string.Join('\n', wrong.Take(15))}");
            Assert.That(wrong, Is.Empty);
        }

        /// <summary>
        /// Saved plays from the server, counted from the statistics which the client keeps.
        /// TSG_PLAY_CASES is a file with lines: path, mode, combo, objects, pp and the data of the play as json, separated by tabs.
        /// </summary>
        [Test]
        public void TestFinishedPlaysLikeOnServer()
        {
            string? file = Environment.GetEnvironmentVariable("TSG_PLAY_CASES");
            if (file == null)
                Assert.Ignore("no plays to compare with");

            var wrong = new List<string>();
            int compared = 0;

            foreach (string[] c in File.ReadAllLines(file!).Select(l => l.Split('\t')))
            {
                var ruleset = rulesetOf(int.Parse(c[1]));
                var data = JsonConvert.DeserializeObject<SavedPlay>(c[5])!;
                var mods = data.Mods.Select(m => m.ToMod(ruleset)).ToArray();

                if (!StableScoreCounter.Supports(mods))
                    continue;

                var score = new ScoreInfo(ruleset: ruleset.RulesetInfo)
                {
                    Mods = mods,
                    MaxCombo = int.Parse(c[2]),
                    Statistics = data.Statistics,
                    MaximumStatistics = data.MaximumStatistics,
                };

                using var performance = ServerPerformance.Create(ruleset, mods, () => File.ReadAllBytes(c[0]));
                double? pp = performance.Count(score, int.Parse(c[3]));
                double expected = double.Parse(c[4], System.Globalization.CultureInfo.InvariantCulture);
                var parts = performance.CountParts(ServerPerformance.HitsOf(score, ruleset.RulesetInfo.OnlineID, int.Parse(c[3])))!.Value;
                var maximum = performance.CountParts(ServerPerformance.HitsOf(ServerPerformance.PerfectPlay(score), ruleset.RulesetInfo.OnlineID, int.Parse(c[3])))!.Value;
                Assert.That(parts.Total, Is.EqualTo(pp));

                // no bar can be longer than that of the perfect play
                foreach (var (part, best) in parts.GetAttributesForDisplay().Zip(maximum.GetAttributesForDisplay()))
                {
                    if (part.Value > best.Value + 0.5)
                        wrong.Add($"{part.DisplayName} {part.Value} of {best.Value}: {string.Join(' ', c[0..5])} {string.Join(' ', mods.Select(m => m.Acronym))}");
                }

                if (Environment.GetEnvironmentVariable("TSG_PLAY_SHOW") == c[4])
                    TestContext.Out.WriteLine(string.Join('\n', parts.GetAttributesForDisplay().Zip(maximum.GetAttributesForDisplay(), (x, y) => $"{x.DisplayName}: {x.Value:N1} of {y.Value:N1}")));
                compared++;
                if (pp == null || Math.Abs(pp.Value - expected) > 1)
                    wrong.Add($"{expected} -> {pp}: {string.Join(' ', c[1..5])} {string.Join(' ', mods.Select(m => m.Acronym))}");
            }

            TestContext.Out.WriteLine($"compared {compared}, different {wrong.Count}\n{string.Join('\n', wrong.Take(60))}");
            Assert.That(wrong, Is.Empty);
        }

        private class SavedPlay
        {
            [JsonProperty("mods")]
            public APIMod[] Mods { get; set; } = [];

            [JsonProperty("statistics")]
            public Dictionary<HitResult, int> Statistics { get; set; } = new Dictionary<HitResult, int>();

            [JsonProperty("maximum_statistics")]
            public Dictionary<HitResult, int> MaximumStatistics { get; set; } = new Dictionary<HitResult, int>();
        }

        private static StableScoreCounter create(int rulesetId, params Mod[] mods)
        {
            var ruleset = rulesetOf(rulesetId);
            var map = new Beatmap { BeatmapInfo = { Ruleset = ruleset.RulesetInfo } };
            return ruleset.CreateStableScoreCounter(map, ruleset.CreateBeatmapConverter(map).Convert(), mods)!;
        }

        private static Ruleset rulesetOf(int id) => id switch
        {
            1 => new TaikoRuleset(),
            2 => new CatchRuleset(),
            3 => new ManiaRuleset(),
            _ => new OsuRuleset(),
        };
    }
}
