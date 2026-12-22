// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using System.Collections.Generic;
using osu.Game.Beatmaps;
using osu.Game.Rulesets.Judgements;
using osu.Game.Rulesets.Mods;
using osu.Game.Rulesets.Objects;
using osu.Game.Rulesets.Scoring;
using osu.Game.Rulesets.Scoring.Legacy;
using osu.Game.Rulesets.Taiko.Objects;

namespace osu.Game.Rulesets.Taiko.Scoring
{
    public class TaikoStableScoreCounter : StableScoreCounter
    {
        private readonly IBeatmap playable;
        private readonly Dictionary<HitObject, int> values = new Dictionary<HitObject, int>();

        public TaikoStableScoreCounter(Ruleset ruleset, IBeatmap source, IBeatmap playable, IReadOnlyList<Mod> mods)
            : base(ruleset, source, mods)
        {
            this.playable = playable;
        }

        protected override void Judge(JudgementResult result)
        {
            switch (result.HitObject)
            {
                case Hit hit:
                    if (result.IsHit)
                    {
                        int value = withKiai(comboValue(result.Type == HitResult.Great ? 300 : 150), hit.StartTime);
                        values[hit] = value;
                        Score += value;
                        Combo++;
                    }
                    else
                        Combo = 0;

                    break;

                // the second key of a big note doubles it
                case Hit.StrongNestedHit strong:
                    if (result.IsHit)
                        Score += values.GetValueOrDefault(strong.Parent);
                    break;

                case DrumRollTick tick:
                    if (result.IsHit)
                    {
                        int value = withKiai(300, tick.StartTime);
                        Score += tick.IsStrong ? value + value / 5 : value;
                    }

                    break;

                case Swell swell:
                    if (result.IsHit)
                        Score += withKiai(comboValue(300), swell.EndTime) * 2;
                    break;
            }
        }

        private int comboValue(int value)
            => value + (int)(value / 35 * 2 * (DifficultyStars + 1) * ModMultiplier) * (Math.Min(100, Combo) / 10);

        private int withKiai(int value, double time)
            => playable.ControlPointInfo.EffectPointAt(time).KiaiMode ? (int)(value * 1.2f) : value;
    }
}
