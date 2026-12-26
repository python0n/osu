// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using System.Collections.Generic;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Containers;
using osu.Game.Rulesets.Judgements;
using osu.Game.Rulesets.Objects;

namespace osu.Game.Rulesets.UI
{
    public partial class JudgementContainer<T> : Container<T>
        where T : DrawableJudgement
    {
        public override bool PropagatePositionalInputSubTree => false;
        public override bool PropagateNonPositionalInputSubTree => false;

        private readonly Dictionary<HitObject, T> activeJudgements = new Dictionary<HitObject, T>();

        public event Action<T>? JudgementRemoved;

        public override void Add(T judgement)
        {
            ArgumentNullException.ThrowIfNull(judgement);

            // remove any existing judgements for the judged object.
            // this can be the case when rewinding.
            if (judgement.JudgedHitObject != null && activeJudgements.TryGetValue(judgement.JudgedHitObject, out var existing))
                Remove(existing, false);

            base.Add(judgement);

            if (judgement.JudgedHitObject != null)
                activeJudgements[judgement.JudgedHitObject] = judgement;
        }

        protected override bool RemoveInternal(Drawable drawable, bool disposeImmediately)
        {
            T? judgement = drawable as T;
            HitObject? judgedHitObject = judgement?.JudgedHitObject;

            if (!base.RemoveInternal(drawable, disposeImmediately))
                return false;

            if (judgedHitObject != null && activeJudgements.TryGetValue(judgedHitObject, out var existing) && ReferenceEquals(existing, judgement))
                activeJudgements.Remove(judgedHitObject);

            if (judgement != null)
                JudgementRemoved?.Invoke(judgement);

            return true;
        }

        protected override void ClearInternal(bool disposeChildren)
        {
            if (JudgementRemoved != null)
            {
                for (int i = 0; i < InternalChildren.Count; i++)
                {
                    if (InternalChildren[i] is T judgement)
                        JudgementRemoved.Invoke(judgement);
                }
            }

            activeJudgements.Clear();
            base.ClearInternal(disposeChildren);
        }
    }
}
