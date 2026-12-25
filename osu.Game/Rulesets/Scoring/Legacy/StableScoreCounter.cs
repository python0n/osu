// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using System.Collections.Generic;
using System.Linq;
using osu.Framework.Bindables;
using osu.Game.Beatmaps;
using osu.Game.Rulesets.Judgements;
using osu.Game.Rulesets.Mods;
using osu.Game.Rulesets.Objects.Legacy;
using osu.Game.Scoring;

namespace osu.Game.Rulesets.Scoring.Legacy
{
    /// <summary>
    /// TSG: counts the score, accuracy and grade of a play the way stable does, judgement by judgement.
    /// The server saves scores with these numbers and all online leaderboards use them.
    /// </summary>
    public abstract class StableScoreCounter
    {
        // the server refuses scores with anything that does not exist in stable, see rules/Conversion.cs in tsg-lazer
        private static readonly HashSet<string> supported_mods = new HashSet<string>
        {
            "NF", "EZ", "HD", "HR", "SD", "PF", "DT", "NC", "HT", "FL", "SO", "TD", "RX", "AP", "CL",
            "FI", "MR", "1K", "2K", "3K", "4K", "5K", "6K", "7K", "8K", "9K", "AT", "CN",
        };

        public IBindable<long> TotalScore => totalScore;

        private readonly BindableLong totalScore = new BindableLong();

        /// <summary>Only 300/100/50/miss count, not the parts of sliders.</summary>
        public readonly BindableDouble Accuracy = new BindableDouble(1) { MinValue = 0, MaxValue = 1 };

        public readonly BindableDouble MinimumAccuracy = new BindableDouble { MinValue = 0, MaxValue = 1 };

        public readonly BindableDouble MaximumAccuracy = new BindableDouble(1) { MinValue = 0, MaxValue = 1 };

        public readonly Bindable<ScoreRank> Rank = new Bindable<ScoreRank>(ScoreRank.X);

        private readonly int rulesetId;
        private readonly bool silver;

        protected readonly int DifficultyStars;
        protected readonly double ModMultiplier;

        /// <summary>Combo as stable counts it.</summary>
        protected int Combo;

        protected double Score;

        /// <summary>Anything else a ruleset has to remember, starts at <see cref="InitialBonus"/>.</summary>
        protected double Bonus;

        protected virtual double InitialBonus => 0;

        private readonly Stack<(double score, int combo, double bonus)> history = new Stack<(double, int, double)>();

        /// <param name="ruleset">The ruleset being played.</param>
        /// <param name="source">The map as it is in the file, before any conversion.</param>
        /// <param name="mods">Mods of the play.</param>
        protected StableScoreCounter(Ruleset ruleset, IBeatmap source, IReadOnlyList<Mod> mods)
        {
            rulesetId = ruleset.RulesetInfo.OnlineID;
            silver = mods.WithoutUncountedCheats().Any(m => m is ModHidden or ModFlashlight || m.Acronym == "FI");
            DifficultyStars = peppyStars(source, ruleset.RulesetInfo.OnlineID);
            ModMultiplier = multiplierOf((ILegacyRuleset)ruleset, mods, LegacyBeatmapConversionDifficultyInfo.FromBeatmap(source));
        }

        /// <summary>
        /// The score multiplier to show for a set of mods: the one which the server uses, or the one of lazer for mods which are not counted like in stable.
        /// </summary>
        /// <param name="ruleset">The ruleset being played.</param>
        /// <param name="mods">Selected mods, or those of a finished play.</param>
        /// <param name="beatmap">The map, in its original ruleset.</param>
        public static double ShownMultiplier(Ruleset ruleset, IReadOnlyList<Mod> mods, IBeatmapInfo beatmap)
        {
            if (ruleset is ILegacyRuleset legacyRuleset && Supports(mods))
                return multiplierOf(legacyRuleset, mods, LegacyBeatmapConversionDifficultyInfo.FromBeatmapInfo(beatmap));

            return ruleset.CreateScoreMultiplierCalculator(new ScoreMultiplierContext(beatmap.Difficulty)).CalculateFor(mods);
        }

        private static double multiplierOf(ILegacyRuleset ruleset, IReadOnlyList<Mod> mods, LegacyBeatmapConversionDifficultyInfo difficulty)
            => ruleset.CreateLegacyScoreSimulator().GetLegacyScoreMultiplier(mods, difficulty) * customSpeedFactor(ruleset, mods, difficulty);

        /// <summary>
        /// Stable knows DT only at 1.5x and HT only at 0.75x. At another speed the bonus or penalty is as big
        /// as the change of speed: DT at 1.25x gives half of the bonus. The same as in rules/LegacyScore.cs in tsg-lazer.
        /// </summary>
        private static double customSpeedFactor(ILegacyRuleset ruleset, IReadOnlyList<Mod> mods, LegacyBeatmapConversionDifficultyInfo difficulty)
        {
            if (mods.OfType<ModRateAdjust>().FirstOrDefault() is not ModRateAdjust mod || mod.SpeedChange.IsDefault)
                return 1;

            double full = ruleset.CreateLegacyScoreSimulator().GetLegacyScoreMultiplier(new Mod[] { mod }, difficulty);
            double wanted = 1 + (full - 1) * (mod.SpeedChange.Value - 1) / (mod.SpeedChange.Default - 1);
            return Math.Max(0.1, wanted) / full;
        }

        public static bool Supports(IReadOnlyList<Mod> mods) => mods.All(m => m is ICheatMod || m is ModClassic || m.Ranked || (supported_mods.Contains(m.Acronym) && m.UsesDefaultConfiguration));

        public void Apply(JudgementResult result)
        {
            history.Push((Score, Combo, Bonus));
            Judge(result);
            update();
        }

        /// <summary>Takes back the last judgement.</summary>
        public void Revert()
        {
            if (history.TryPop(out var previous))
                (Score, Combo, Bonus) = previous;
            update();
        }

        public void Reset()
        {
            history.Clear();
            (Score, Combo, Bonus) = (0, 0, InitialBonus);
            Rank.Value = perfect;
            update();
        }

        /// <summary>For a play which is being watched: what its player has at the moment.</summary>
        public void SetTo(long score, int combo)
        {
            history.Clear();
            (Score, Combo) = (score, combo);
            update();
        }

        /// <summary>
        /// Counts accuracy and grade. The same as in rules/Conversion.cs in tsg-lazer.
        /// </summary>
        /// <param name="results">Results so far.</param>
        /// <param name="maximum">Results of a perfect play of the whole map.</param>
        public void UpdateAccuracy(IReadOnlyDictionary<HitResult, int> results, IReadOnlyDictionary<HitResult, int> maximum)
        {
            (double points, double total, double good) = count(rulesetId, results);
            double all = Math.Max(total, count(rulesetId, maximum).total);

            Accuracy.Value = total > 0 ? points / total : 1;
            MinimumAccuracy.Value = all > 0 ? points / all : 0;
            MaximumAccuracy.Value = all > 0 ? (points + all - total) / all : 1;

            if (Rank.Value != ScoreRank.F)
                Rank.Value = total > 0 ? rankFrom(results, total, good) : perfect;
        }

        /// <summary>Accuracy as it is counted in stable.</summary>
        public static double AccuracyOf(int rulesetId, IReadOnlyDictionary<HitResult, int> results)
        {
            (double points, double total, _) = count(rulesetId, results);
            return total > 0 ? points / total : 1;
        }

        /// <summary>
        /// Where the grades of stable begin on a scale of accuracy, for a play with the given results.
        /// In osu! and osu!taiko they depend on how many hits were 300s and on misses, so in every play they are somewhere else:
        /// this is the accuracy it would have with just enough 300s for the grade, and the same mix of all the other hits.
        /// </summary>
        public static (double c, double b, double a, double s) AccuracyCutoffs(int rulesetId, IReadOnlyDictionary<HitResult, int> results)
        {
            switch (rulesetId)
            {
                case 2:
                    return (0.85, 0.9, 0.94, 0.98);

                case 3:
                    return (0.7, 0.8, 0.9, 0.95);
            }

            (double points, double total, double good) = count(rulesetId, results);
            // how much a hit other than a 300 was worth on average
            double others = total > good ? (points - good) / (total - good) : 1 / 3.0;

            // a play with a miss can't get an S, so its A goes on until the usual beginning of S
            return results.GetValueOrDefault(HitResult.Miss) == 0
                ? (accuracyWith(0.6), accuracyWith(0.7), accuracyWith(0.8), accuracyWith(0.9))
                : (accuracyWith(0.6), accuracyWith(0.8), accuracyWith(0.9), Math.Max(0.97, accuracyWith(0.9) + 0.01));

            // exactly at the beginning of a grade is still the lower one
            double accuracyWith(double greats) => greats + (1 - greats) * others + 0.000001;
        }

        /// <summary>The grade of a failed play does not change any more.</summary>
        public void Fail() => Rank.Value = ScoreRank.F;

        private ScoreRank perfect => silver ? ScoreRank.XH : ScoreRank.X;

        /// <summary>Points for accuracy, where a perfect hit is 1, how many hits there were, and how many of them were 300s.</summary>
        private static (double points, double total, double good) count(int rulesetId, IReadOnlyDictionary<HitResult, int> results)
        {
            int great = of(HitResult.Great), ok = of(HitResult.Ok), meh = of(HitResult.Meh), miss = of(HitResult.Miss);

            switch (rulesetId)
            {
                case 1:
                    return (great + ok / 2.0, great + ok + miss, great);

                case 2:
                    int caught = great + of(HitResult.LargeTickHit) + of(HitResult.SmallTickHit);
                    return (caught, caught + miss + of(HitResult.LargeTickMiss) + of(HitResult.SmallTickMiss), great);

                case 3:
                    int perfects = of(HitResult.Perfect), goods = of(HitResult.Good);
                    return (perfects + great + goods * 2 / 3.0 + ok / 3.0 + meh / 6.0, perfects + great + goods + ok + meh + miss, great);

                default:
                    return (great + ok / 3.0 + meh / 6.0, great + ok + meh + miss, great);
            }

            int of(HitResult result) => results.GetValueOrDefault(result);
        }

        private ScoreRank rankFrom(IReadOnlyDictionary<HitResult, int> results, double total, double good)
        {
            var s = silver ? ScoreRank.SH : ScoreRank.S;
            double accuracy = Accuracy.Value;

            switch (rulesetId)
            {
                case 2:
                    return accuracy == 1 ? perfect
                        : accuracy > 0.98 ? s
                        : accuracy > 0.94 ? ScoreRank.A
                        : accuracy > 0.9 ? ScoreRank.B
                        : accuracy > 0.85 ? ScoreRank.C : ScoreRank.D;

                case 3:
                    return accuracy == 1 ? perfect
                        : accuracy > 0.95 ? s
                        : accuracy > 0.9 ? ScoreRank.A
                        : accuracy > 0.8 ? ScoreRank.B
                        : accuracy > 0.7 ? ScoreRank.C : ScoreRank.D;

                default:
                    bool noMiss = results.GetValueOrDefault(HitResult.Miss) == 0;
                    double greats = good / total;

                    if (good == total)
                        return perfect;
                    if (greats > 0.9 && results.GetValueOrDefault(HitResult.Meh) / total <= 0.01 && noMiss)
                        return s;
                    if ((greats > 0.8 && noMiss) || greats > 0.9)
                        return ScoreRank.A;
                    if ((greats > 0.7 && noMiss) || greats > 0.8)
                        return ScoreRank.B;

                    return greats > 0.6 ? ScoreRank.C : ScoreRank.D;
            }
        }

        private void update() => totalScore.Value = (long)Math.Round(Score);

        protected abstract void Judge(JudgementResult result);

        /// <summary>A 300/100/50/miss with the combo multiplier.</summary>
        protected void JudgeMain(HitResult result)
        {
            if (result.IsHit())
            {
                Score += ComboHit(result);
                Combo++;
            }
            else
                Combo = 0;
        }

        /// <summary>A few points and one combo, broken by a miss.</summary>
        protected void JudgeTick(HitResult result, int points)
        {
            if (result.IsHit())
            {
                Score += points;
                Combo++;
            }
            else
                Combo = 0;
        }

        protected int ComboHit(HitResult result)
        {
            int value = ValueOf(result);
            return value + (int)(Math.Max(0, Combo - 1) * (value / 25 * (DifficultyStars * ModMultiplier)));
        }

        protected static int ValueOf(HitResult result)
        {
            switch (result)
            {
                case HitResult.Great:
                case HitResult.Perfect:
                    return 300;

                case HitResult.Good:
                    return 200;

                case HitResult.Ok:
                    return 100;

                case HitResult.Meh:
                    return 50;

                default:
                    return 0;
            }
        }

        private static int peppyStars(IBeatmap map, int rulesetId)
        {
            int drain = 0;

            if (map.HitObjects.Count > 0)
            {
                int breaks = map.Breaks.Sum(b => (int)Math.Round(b.EndTime) - (int)Math.Round(b.StartTime));
                drain = ((int)Math.Round(map.HitObjects[^1].StartTime) - (int)Math.Round(map.HitObjects[0].StartTime) - breaks) / 1000;
            }

            var difficulty = map.Difficulty.Clone();
            if (rulesetId == 1)
                difficulty.CircleSize = 2;

            return LegacyRulesetExtensions.CalculateDifficultyPeppyStars(difficulty, map.HitObjects.Count, drain);
        }
    }
}
