// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System.Collections.Generic;
using osu.Game.Beatmaps;
using osu.Game.Rulesets.Judgements;
using osu.Game.Rulesets.Mods;
using osu.Game.Rulesets.Osu.Objects;
using osu.Game.Rulesets.Scoring;
using osu.Game.Rulesets.Scoring.Legacy;

namespace osu.Game.Rulesets.Osu.Scoring
{
    public class OsuStableScoreCounter : StableScoreCounter
    {
        private readonly Dictionary<SliderHeadCircle, HitResult> heads = new Dictionary<SliderHeadCircle, HitResult>();

        public OsuStableScoreCounter(Ruleset ruleset, IBeatmap source, IReadOnlyList<Mod> mods)
            : base(ruleset, source, mods)
        {
        }

        protected override void Judge(JudgementResult result)
        {
            switch (result.HitObject)
            {
                case SliderHeadCircle head:
                    heads[head] = result.Type;
                    JudgeTick(result.Type, 30);
                    break;

                case SliderTailCircle:
                    // a missed end does not break the combo
                    if (result.IsHit)
                        JudgeTick(result.Type, 30);
                    break;

                case SliderRepeat:
                    JudgeTick(result.Type, 30);
                    break;

                case SliderTick:
                    JudgeTick(result.Type, 10);
                    break;

                case Slider slider:
                {
                    // without Classic only the head is judged with 300/100/50
                    var value = result.Judgement.MaxResult == HitResult.Great
                        ? result.Type
                        : heads.GetValueOrDefault(slider.HeadCircle, HitResult.Miss);

                    if (value.IsHit())
                        Score += ComboHit(value);
                    break;
                }

                case SpinnerBonusTick:
                    if (result.IsHit)
                        Score += 1100;
                    break;

                case SpinnerTick:
                    if (result.IsHit)
                        Score += 100;
                    break;

                case Spinner:
                case HitCircle:
                    JudgeMain(result.Type);
                    break;
            }
        }
    }
}
