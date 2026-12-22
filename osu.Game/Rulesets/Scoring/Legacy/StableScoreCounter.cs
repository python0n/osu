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

namespace osu.Game.Rulesets.Scoring.Legacy
{
    /// <summary>
    /// TSG: counts the score of a play the way stable does, judgement by judgement.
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
            DifficultyStars = peppyStars(source, ruleset.RulesetInfo.OnlineID);
            ModMultiplier = ((ILegacyRuleset)ruleset).CreateLegacyScoreSimulator()
                                                     .GetLegacyScoreMultiplier(mods, LegacyBeatmapConversionDifficultyInfo.FromBeatmap(source))
                            * customSpeedFactor(ruleset, mods, LegacyBeatmapConversionDifficultyInfo.FromBeatmap(source));
        }

        /// <summary>
        /// Stable knows DT only at 1.5x and HT only at 0.75x. At another speed the bonus or penalty is as big
        /// as the change of speed: DT at 1.25x gives half of the bonus. The same as in rules/LegacyScore.cs in tsg-lazer.
        /// </summary>
        private static double customSpeedFactor(Ruleset ruleset, IReadOnlyList<Mod> mods, LegacyBeatmapConversionDifficultyInfo difficulty)
        {
            if (mods.OfType<ModRateAdjust>().FirstOrDefault() is not ModRateAdjust mod || mod.SpeedChange.IsDefault)
                return 1;

            double full = ((ILegacyRuleset)ruleset).CreateLegacyScoreSimulator().GetLegacyScoreMultiplier(new Mod[] { mod }, difficulty);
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
            update();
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
