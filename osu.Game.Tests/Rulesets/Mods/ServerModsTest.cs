// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using System.Linq;
using NUnit.Framework;
using osu.Game.Beatmaps;
using osu.Game.Rulesets;
using osu.Game.Rulesets.Catch;
using osu.Game.Rulesets.Mania;
using osu.Game.Rulesets.Mods;
using osu.Game.Rulesets.Osu;
using osu.Game.Rulesets.Osu.Mods;
using osu.Game.Rulesets.Scoring.Legacy;
using osu.Game.Rulesets.Taiko;

namespace osu.Game.Tests.Rulesets.Mods
{
    /// <summary>
    /// TSG: what the menus say about mods has to be what the server does with them, see rules/Conversion.cs and rules/LegacyScore.cs in tsg-lazer.
    /// </summary>
    [TestFixture]
    public class ServerModsTest
    {
        // every mod which the server saves without pp and out of the leaderboards, the rest is ranked
        [TestCase(0, "ST TP DA RD MR TR WG SI GR DF WU WD BR AD MG RP AS FR BU SY DP BM")]
        [TestCase(1, "SR RD DA CS WU WD AS")]
        [TestCase(2, "DA MR WU WD FF MF SY")]
        [TestCase(3, "NR RD DS DA IN CS HO 10K WU WD AS")]
        public void TestUnranked(int rulesetId, string unranked)
        {
            var mods = create(rulesetId).CreateAllMods().Where(m => m.UserPlayable && !m.Ranked).Select(m => m.Acronym);
            Assert.That(mods, Is.EquivalentTo(unranked.Split(' ')));
        }

        [TestCase(0, "HD", 1.06)]
        [TestCase(0, "HR", 1.06)]
        [TestCase(0, "DT", 1.12)]
        [TestCase(0, "FL", 1.12)]
        [TestCase(0, "EZ", 0.5)]
        [TestCase(0, "HT", 0.3)]
        [TestCase(0, "CL", 1)]
        [TestCase(0, "RX", 0)]
        [TestCase(0, "AA", 1)]
        [TestCase(1, "DT", 1.12)]
        [TestCase(2, "DT", 1.06)]
        [TestCase(3, "HT", 0.5)]
        [TestCase(3, "4K", 1)]
        public void TestMultiplier(int rulesetId, string acronym, double expected)
        {
            var ruleset = create(rulesetId);
            Assert.That(StableScoreCounter.ShownMultiplier(ruleset, new[] { ruleset.CreateModFromAcronym(acronym)! }, map(ruleset)), Is.EqualTo(expected).Within(0.0001));
        }

        [TestCase(1.25, 1.06)]
        [TestCase(2, 1.24)]
        public void TestMultiplierOfCustomSpeed(double speed, double expected)
        {
            var ruleset = create(0);
            var mods = new Mod[] { new OsuModDoubleTime { SpeedChange = { Value = speed } } };
            Assert.That(StableScoreCounter.ShownMultiplier(ruleset, mods, map(ruleset)), Is.EqualTo(expected).Within(0.0001));
        }

        // plays with these are counted by the client alone
        [Test]
        public void TestMultiplierOfUnsupportedMod()
        {
            var ruleset = create(0);
            var mods = new[] { ruleset.CreateModFromAcronym("WU")! };
            double lazer = ruleset.CreateScoreMultiplierCalculator(new Game.Rulesets.Scoring.ScoreMultiplierContext(new BeatmapDifficulty())).CalculateFor(mods);
            Assert.That(StableScoreCounter.ShownMultiplier(ruleset, mods, map(ruleset)), Is.EqualTo(lazer));
        }

        private static BeatmapInfo map(Ruleset ruleset) => new BeatmapInfo(ruleset.RulesetInfo, new BeatmapDifficulty { CircleSize = 4 });

        private static Ruleset create(int id) => id switch
        {
            0 => new OsuRuleset(),
            1 => new TaikoRuleset(),
            2 => new CatchRuleset(),
            3 => new ManiaRuleset(),
            _ => throw new ArgumentOutOfRangeException(nameof(id)),
        };
    }
}
