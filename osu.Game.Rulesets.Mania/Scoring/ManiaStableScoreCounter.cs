// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using System.Collections.Generic;
using System.Linq;
using osu.Game.Beatmaps;
using osu.Game.Rulesets.Judgements;
using osu.Game.Rulesets.Mania.Objects;
using osu.Game.Rulesets.Mods;
using osu.Game.Rulesets.Scoring;
using osu.Game.Rulesets.Scoring.Legacy;

namespace osu.Game.Rulesets.Mania.Scoring
{
    /// <summary>
    /// Half of the million comes from the results, half from a bonus that drops with bad hits.
    /// </summary>
    public class ManiaStableScoreCounter : StableScoreCounter
    {
        protected override double InitialBonus => 100;

        private readonly double perNote;

        public ManiaStableScoreCounter(Ruleset ruleset, IBeatmap source, IBeatmap playable, IReadOnlyList<Mod> mods)
            : base(ruleset, source, mods)
        {
            int notes = playable.HitObjects.Sum(h => h is HoldNote ? 2 : 1);
            perNote = 1_000_000 * ModMultiplier * 0.5 / Math.Max(1, notes);
            Bonus = InitialBonus;
        }

        protected override void Judge(JudgementResult result)
        {
            // heads and tails of hold notes are notes too
            if (result.HitObject is not Note)
                return;

            (int value, int bonusValue, double change) = result.Type switch
            {
                HitResult.Perfect => (320, 32, 2.0),
                HitResult.Great => (300, 32, 1.0),
                HitResult.Good => (200, 16, -8),
                HitResult.Ok => (100, 8, -24),
                HitResult.Meh => (50, 4, -44),
                _ => (0, 0, -100),
            };

            Bonus = Math.Clamp(Bonus + change, 0, 100);
            Score += perNote * value / 320 + perNote * bonusValue * Math.Sqrt(Bonus) / 320;
        }
    }
}
