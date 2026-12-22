// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System.Collections.Generic;
using osu.Game.Beatmaps;
using osu.Game.Rulesets.Catch.Objects;
using osu.Game.Rulesets.Judgements;
using osu.Game.Rulesets.Mods;
using osu.Game.Rulesets.Scoring.Legacy;

namespace osu.Game.Rulesets.Catch.Scoring
{
    public class CatchStableScoreCounter : StableScoreCounter
    {
        public CatchStableScoreCounter(Ruleset ruleset, IBeatmap source, IReadOnlyList<Mod> mods)
            : base(ruleset, source, mods)
        {
        }

        protected override void Judge(JudgementResult result)
        {
            switch (result.HitObject)
            {
                case Banana:
                    if (result.IsHit)
                        Score += 1100;
                    break;

                case TinyDroplet:
                    if (result.IsHit)
                        Score += 10;
                    break;

                case Droplet:
                    JudgeTick(result.Type, 100);
                    break;

                case Fruit:
                    JudgeMain(result.Type);
                    break;
            }
        }
    }
}
