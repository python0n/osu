// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using System.Collections.Generic;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Containers;
using osu.Framework.Graphics.Primitives;
using osu.Game.Screens.Play;
using osuTK;

namespace osu.Game.Rulesets.Osu.Objects.Drawables
{
    /// <summary>
    /// Manages <see cref="DrawableSliderTick"/> children for a <see cref="DrawableSlider"/>,
    /// keeping off-screen ticks out of the active visual tree while judging all ticks in chronological order.
    /// </summary>
    internal partial class SliderTickContainer : Container<DrawableSliderTick>
    {
        private readonly DrawableSlider slider;
        private readonly List<DrawableSliderTick> ticks = new List<DrawableSliderTick>();
        private readonly List<DrawableSliderTick> potentiallyVisibleTicks = new List<DrawableSliderTick>();

        private bool visibilityCacheValid;
        private float cachedMinX;
        private float cachedMaxX;
        private float cachedMinY;
        private float cachedMaxY;

        private int nextUnjudgedIndex;
        private double lastJudgeTime = double.NegativeInfinity;

        public override bool PropagatePositionalInputSubTree => false;
        public override bool PropagateNonPositionalInputSubTree => false;
        protected override bool RequiresChildrenUpdate => true;

        public SliderTickContainer(DrawableSlider slider)
        {
            this.slider = slider;
            RelativeSizeAxes = Axes.Both;
            AlwaysPresent = true;
        }

        internal void InvalidateVisibilityCache() => visibilityCacheValid = false;

        public override void Add(DrawableSliderTick drawable)
        {
            drawable.TickContainer = this;
            ticks.Add(drawable);
            visibilityCacheValid = false;
            base.Add(drawable);
        }

        public override bool Remove(DrawableSliderTick drawable, bool disposeImmediately)
        {
            drawable.TickContainer = null;
            ticks.Remove(drawable);
            potentiallyVisibleTicks.Remove(drawable);
            visibilityCacheValid = false;
            nextUnjudgedIndex = 0;
            return base.Remove(drawable, disposeImmediately);
        }

        public override void Clear(bool disposeChildren)
        {
            for (int i = 0; i < ticks.Count; i++)
                ticks[i].TickContainer = null;

            ticks.Clear();
            potentiallyVisibleTicks.Clear();
            visibilityCacheValid = false;
            nextUnjudgedIndex = 0;
            lastJudgeTime = double.NegativeInfinity;

            base.Clear(disposeChildren);
        }

        protected override bool CheckChildrenLife()
        {
            int count = ticks.Count;
            if (count == 0)
                return false;

            if (!tryGetLocalViewportBounds(out float minX, out float maxX, out float minY, out float maxY))
            {
                visibilityCacheValid = false;

                for (int i = 0; i < count; i++)
                    ticks[i].ActivateVisual();

                return base.CheckChildrenLife();
            }

            bool anyAliveChanged = false;

            if (!visibilityCacheValid || minX != cachedMinX || maxX != cachedMaxX || minY != cachedMinY || maxY != cachedMaxY)
            {
                cachedMinX = minX;
                cachedMaxX = maxX;
                cachedMinY = minY;
                cachedMaxY = maxY;
                visibilityCacheValid = true;

                potentiallyVisibleTicks.Clear();

                for (int i = 0; i < count; i++)
                {
                    DrawableSliderTick tick = ticks[i];
                    Vector2 pos = tick.BasePosition;

                    if (pos.X >= minX && pos.X <= maxX && pos.Y >= minY && pos.Y <= maxY)
                    {
                        potentiallyVisibleTicks.Add(tick);
                    }
                    else if (tick.IsAlive)
                    {
                        MakeChildDead(tick);
                        tick.DeactivateVisual();
                        anyAliveChanged = true;
                    }
                }
            }

            double currentTime = Time.Current;

            for (int i = 0; i < potentiallyVisibleTicks.Count; i++)
            {
                DrawableSliderTick tick = potentiallyVisibleTicks[i];
                bool shouldBeAlive = tick.LifetimeStart <= currentTime && currentTime < tick.LifetimeEnd;

                if (shouldBeAlive)
                {
                    if (!tick.IsAlive)
                    {
                        if (tick.LoadState < LoadState.Ready)
                            LoadComponent(tick);

                        tick.ActivateVisual();
                        MakeChildAlive(tick);
                        anyAliveChanged = true;
                    }
                }
                else if (tick.IsAlive)
                {
                    MakeChildDead(tick);
                    tick.DeactivateVisual();
                    anyAliveChanged = true;
                }
            }

            return anyAliveChanged;
        }

        private bool tryGetLocalViewportBounds(out float minX, out float maxX, out float minY, out float maxY)
        {
            RectangleF screenBounds = ChildMaskingBounds;

            if (!IsLoaded || screenBounds.Width <= 0 || screenBounds.Height <= 0)
            {
                minX = maxX = minY = maxY = 0;
                return false;
            }

            Vector2 origin = slider.OriginPosition;
            Vector2 c0 = ToLocalSpace(screenBounds.TopLeft) - origin;
            Vector2 c1 = ToLocalSpace(screenBounds.TopRight) - origin;
            Vector2 c2 = ToLocalSpace(screenBounds.BottomLeft) - origin;
            Vector2 c3 = ToLocalSpace(screenBounds.BottomRight) - origin;

            minX = MathF.Min(MathF.Min(c0.X, c1.X), MathF.Min(c2.X, c3.X));
            maxX = MathF.Max(MathF.Max(c0.X, c1.X), MathF.Max(c2.X, c3.X));
            minY = MathF.Min(MathF.Min(c0.Y, c1.Y), MathF.Min(c2.Y, c3.Y));
            maxY = MathF.Max(MathF.Max(c0.Y, c1.Y), MathF.Max(c2.Y, c3.Y));

            if (!float.IsFinite(minX) || !float.IsFinite(maxX) || !float.IsFinite(minY) || !float.IsFinite(maxY))
                return false;

            // Conservative margin covering legacy/argon tick sizes, 1.5x hit scale, elastic overshoot, Wiggle mod, and shake.
            float margin = MathF.Max(OsuHitObject.OBJECT_RADIUS * 4f * MathF.Max(slider.HitObject.Scale, 1f), 256f);
            minX -= margin;
            maxX += margin;
            minY -= margin;
            maxY += margin;
            return true;
        }

        protected override void UpdateAfterChildren()
        {
            base.UpdateAfterChildren();

            int count = ticks.Count;
            if (count == 0)
                return;

            if ((Clock as IGameplayClock)?.IsRewinding == true)
            {
                nextUnjudgedIndex = 0;
                return;
            }

            double currentTime = Time.Current;

            if (currentTime < lastJudgeTime)
                nextUnjudgedIndex = 0;

            lastJudgeTime = currentTime;

            while (nextUnjudgedIndex < count)
            {
                DrawableSliderTick tick = ticks[nextUnjudgedIndex];

                if (tick.Judged)
                {
                    nextUnjudgedIndex++;
                    continue;
                }

                if (currentTime < tick.HitObject.StartTime)
                    break;

                tick.UpdateManagedResult();

                if (!tick.Judged)
                    break;

                nextUnjudgedIndex++;
            }
        }
    }
}
