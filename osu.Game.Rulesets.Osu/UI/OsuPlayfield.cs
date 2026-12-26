// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using osu.Framework.Allocation;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Containers;
using osu.Framework.Graphics.Primitives;
using osu.Game.Beatmaps;
using osu.Game.Rulesets.Judgements;
using osu.Game.Rulesets.Objects;
using osu.Game.Rulesets.Objects.Drawables;
using osu.Game.Rulesets.Objects.Legacy;
using osu.Game.Rulesets.Osu.Beatmaps;
using osu.Game.Rulesets.Osu.Configuration;
using osu.Game.Rulesets.Osu.Objects;
using osu.Game.Rulesets.Osu.Objects.Drawables;
using osu.Game.Rulesets.Osu.Objects.Drawables.Connections;
using osu.Game.Rulesets.Osu.UI.Cursor;
using osu.Game.Rulesets.Scoring;
using osu.Game.Rulesets.UI;
using osuTK;

namespace osu.Game.Rulesets.Osu.UI
{
    [Cached]
    public partial class OsuPlayfield : Playfield
    {
        private readonly Container borderContainer;
        private readonly PlayfieldBorder playfieldBorder;
        private readonly ProxyContainer approachCircles;
        private readonly ProxyContainer spinnerProxies;
        private readonly JudgementContainer<DrawableOsuJudgement> judgementLayer;

        private readonly JudgementPooler<DrawableOsuJudgement> judgementPooler;

        // For osu! gameplay, everything is always on screen.
        // Skipping masking calculations improves performance in intense beatmaps (ie. https://osu.ppy.sh/beatmapsets/150945#osu/372245)
        public override bool UpdateSubTreeMasking() => false;

        public SmokeContainer Smoke { get; }
        public FollowPointRenderer FollowPoints { get; }

        public static readonly Vector2 BASE_SIZE = new Vector2(512, 384);

        protected override GameplayCursorContainer? CreateCursor() => new OsuCursorContainer();

        public override Quad SkinnableComponentScreenSpaceDrawQuad => playfieldBorder.ScreenSpaceDrawQuad;

        private readonly Container judgementAboveHitObjectLayer;

        public OsuPlayfield()
        {
            Anchor = Anchor.Centre;
            Origin = Anchor.Centre;

            InternalChildren = new Drawable[]
            {
                borderContainer = new Container
                {
                    RelativeSizeAxes = Axes.Both,
                    Child = playfieldBorder = new PlayfieldBorder { RelativeSizeAxes = Axes.Both },
                },
                Smoke = new SmokeContainer { RelativeSizeAxes = Axes.Both },
                spinnerProxies = new ProxyContainer { RelativeSizeAxes = Axes.Both },
                FollowPoints = new FollowPointRenderer { RelativeSizeAxes = Axes.Both },
                judgementLayer = new JudgementContainer<DrawableOsuJudgement> { RelativeSizeAxes = Axes.Both },
                HitObjectContainer,
                judgementAboveHitObjectLayer = new NonInteractiveContainer { RelativeSizeAxes = Axes.Both },
                approachCircles = new ProxyContainer { RelativeSizeAxes = Axes.Both },
            };

            judgementLayer.JudgementRemoved += onJudgementRemoved;

            HitPolicy = new StartTimeOrderedHitPolicy();

            AddInternal(judgementPooler = new JudgementPooler<DrawableOsuJudgement>(new[]
            {
                HitResult.Great,
                HitResult.Ok,
                HitResult.Meh,
                HitResult.Miss,
                HitResult.LargeTickHit,
                HitResult.SliderTailHit,
                HitResult.LargeTickMiss,
                HitResult.IgnoreMiss,
            }));

            NewResult += onNewResult;
        }

        private IHitPolicy hitPolicy;

        public IHitPolicy HitPolicy
        {
            get => hitPolicy;
            [MemberNotNull(nameof(hitPolicy))]
            set
            {
                hitPolicy = value ?? throw new ArgumentNullException(nameof(value));
                hitPolicy.HitObjectContainer = HitObjectContainer;
            }
        }

        protected override void OnNewDrawableHitObject(DrawableHitObject drawable)
        {
            ((DrawableOsuHitObject)drawable).CheckHittable = hitPolicy.CheckHittable;

            Debug.Assert(!drawable.IsLoaded, $"Already loaded {nameof(DrawableHitObject)} is added to {nameof(OsuPlayfield)}");
            drawable.OnLoadComplete += onDrawableHitObjectLoaded;
        }

        private void onDrawableHitObjectLoaded(Drawable drawable)
        {
            // note: `Slider`'s `ProxiedLayer` is added when its nested `DrawableHitCircle` is loaded.
            switch (drawable)
            {
                case DrawableSpinner:
                    spinnerProxies.Add(drawable.CreateProxy());
                    break;

                case DrawableHitCircle hitCircle:
                    approachCircles.Add(hitCircle.ProxiedLayer.CreateProxy());
                    break;
            }
        }

        private void onJudgementRemoved(DrawableOsuJudgement judgement)
        {
            var proxy = judgement.ProxiedAboveHitObjectsContent;

            if (proxy.Parent == judgementAboveHitObjectLayer)
                judgementAboveHitObjectLayer.Remove(proxy, false);
        }

        [BackgroundDependencyLoader]
        private void load(OsuRulesetConfigManager? config, IBeatmap? beatmap)
        {
            config?.BindWith(OsuRulesetSetting.PlayfieldBorderStyle, playfieldBorder.PlayfieldBorderStyle);

            var osuBeatmap = (OsuBeatmap?)beatmap;

            RegisterPool<HitCircle, DrawableHitCircle>(20, 100);

            // Size slider and nested object pools from peak concurrent slider demand to avoid mid-map construction bursts.
            int peakConcurrentSliders = 0;
            int peakConcurrentTicks = 0;
            int peakConcurrentRepeats = 0;

            if (osuBeatmap != null)
                calculatePeakSliderPoolDemand(osuBeatmap, out peakConcurrentSliders, out peakConcurrentTicks, out peakConcurrentRepeats);

            RegisterPool<Slider, DrawableSlider>(Math.Clamp(peakConcurrentSliders, 20, 128), Math.Max(peakConcurrentSliders, 100));
            RegisterPool<SliderHeadCircle, DrawableSliderHead>(Math.Clamp(peakConcurrentSliders, 20, 128), Math.Max(peakConcurrentSliders, 100));
            RegisterPool<SliderTailCircle, DrawableSliderTail>(Math.Clamp(peakConcurrentSliders, 20, 128), Math.Max(peakConcurrentSliders, 100));
            RegisterPool<SliderTick, DrawableSliderTick>(Math.Clamp(peakConcurrentTicks, 20, 4096), Math.Max(peakConcurrentTicks, 200));
            RegisterPool<SliderRepeat, DrawableSliderRepeat>(Math.Clamp(peakConcurrentRepeats, 20, 1024), Math.Max(peakConcurrentRepeats, 200));

            RegisterPool<Spinner, DrawableSpinner>(2, 20);
            RegisterPool<SpinnerTick, DrawableSpinnerTick>(10, 200);
            RegisterPool<SpinnerBonusTick, DrawableSpinnerBonusTick>(10, 200);

            if (beatmap != null)
                ApplyCircleSizeToPlayfieldBorder(beatmap);
        }

        protected void ApplyCircleSizeToPlayfieldBorder(IBeatmap beatmap)
        {
            borderContainer.Padding = new MarginPadding(OsuHitObject.OBJECT_RADIUS * -LegacyRulesetExtensions.CalculateScaleFromCircleSize(beatmap.Difficulty.CircleSize, true));
        }

        protected override HitObjectLifetimeEntry CreateLifetimeEntry(HitObject hitObject) => new OsuHitObjectLifetimeEntry(hitObject);

        protected override void OnHitObjectAdded(HitObject hitObject)
        {
            base.OnHitObjectAdded(hitObject);
            FollowPoints.AddFollowPoints((OsuHitObject)hitObject);
        }

        protected override void OnHitObjectRemoved(HitObject hitObject)
        {
            base.OnHitObjectRemoved(hitObject);
            FollowPoints.RemoveFollowPoints((OsuHitObject)hitObject);
        }

        private void onNewResult(DrawableHitObject judgedObject, JudgementResult result)
        {
            // Hitobjects that block future hits should miss previous hitobjects if they're hit out-of-order.
            hitPolicy.HandleHit(judgedObject);

            if (!judgedObject.DisplayResult || !DisplayJudgements.Value)
                return;

            if (judgedObject is DrawableOsuHitObject osuObject && !isJudgementPotentiallyVisible(osuObject))
                return;

            var explosion = judgementPooler.Get(result.Type, doj => doj.Apply(result, judgedObject));

            if (explosion == null)
                return;

            judgementLayer.Add(explosion);

            var proxy = explosion.ProxiedAboveHitObjectsContent;
            float depth = (float)-result.TimeAbsolute;

            if (proxy.Parent == null)
            {
                proxy.Depth = depth;
                judgementAboveHitObjectLayer.Add(proxy);
            }
            else
            {
                judgementAboveHitObjectLayer.ChangeChildDepth(proxy, depth);
            }
        }

        private static void calculatePeakSliderPoolDemand(OsuBeatmap beatmap, out int peakSliders, out int peakTicks, out int peakRepeats)
        {
            var events = new List<(double time, int sliderDelta, int tickDelta, int repeatDelta)>();

            foreach (var slider in beatmap.HitObjects.OfType<Slider>())
            {
                int tickCount = 0;

                for (int i = 0; i < slider.NestedHitObjects.Count; i++)
                {
                    if (slider.NestedHitObjects[i] is SliderTick)
                        tickCount++;
                }

                int repeatCount = slider.RepeatCount;
                events.Add((slider.StartTime - slider.TimePreempt, 1, tickCount, repeatCount));
                events.Add((slider.EndTime + 240, -1, -tickCount, -repeatCount));
            }

            // Process additions before removals at equal timestamps for a conservative peak estimate.
            events.Sort(static (a, b) =>
            {
                int cmp = a.time.CompareTo(b.time);
                return cmp != 0 ? cmp : b.sliderDelta.CompareTo(a.sliderDelta);
            });

            peakSliders = peakTicks = peakRepeats = 0;
            int currentSliders = 0;
            int currentTicks = 0;
            int currentRepeats = 0;

            for (int i = 0; i < events.Count; i++)
            {
                var e = events[i];
                currentSliders += e.sliderDelta;
                currentTicks += e.tickDelta;
                currentRepeats += e.repeatDelta;

                if (currentSliders > peakSliders) peakSliders = currentSliders;
                if (currentTicks > peakTicks) peakTicks = currentTicks;
                if (currentRepeats > peakRepeats) peakRepeats = currentRepeats;
            }
        }

        private bool isJudgementPotentiallyVisible(DrawableOsuHitObject osuObject)
        {
            RectangleF screenBounds = ChildMaskingBounds;
            if (screenBounds.Width <= 0 || screenBounds.Height <= 0)
                return true;

            Vector2 screenPos = osuObject switch
            {
                DrawableSlider slider => slider.TailCircle.ToScreenSpace(slider.TailCircle.OriginPosition),
                DrawableSliderTick tick => tick.GetScreenSpacePosition(),
                _ => osuObject.ToScreenSpace(osuObject.OriginPosition),
            };

            if (!float.IsFinite(screenPos.X) || !float.IsFinite(screenPos.Y))
                return true;

            float playfieldScale = MathF.Max(1f, ScreenSpaceDrawQuad.AABBFloat.Width / BASE_SIZE.X);
            float margin = MathF.Max(512f * playfieldScale, MathF.Max(screenBounds.Width, screenBounds.Height) * 0.5f);

            return screenBounds.Inflate(margin).Contains(screenPos);
        }

        public override bool ReceivePositionalInputAt(Vector2 screenSpacePos) => HitObjectContainer.ReceivePositionalInputAt(screenSpacePos);

        private OsuResumeOverlay.OsuResumeOverlayInputBlocker? resumeInputBlocker;

        public void AttachResumeOverlayInputBlocker(OsuResumeOverlay.OsuResumeOverlayInputBlocker resumeInputBlocker)
        {
            Debug.Assert(this.resumeInputBlocker == null);
            this.resumeInputBlocker = resumeInputBlocker;
            AddInternal(resumeInputBlocker);
        }

        private partial class ProxyContainer : LifetimeManagementContainer
        {
            public void Add(Drawable proxy) => AddInternal(proxy);
        }

        private partial class NonInteractiveContainer : Container
        {
            public override bool PropagatePositionalInputSubTree => false;
            public override bool PropagateNonPositionalInputSubTree => false;
        }

        private class OsuHitObjectLifetimeEntry : HitObjectLifetimeEntry
        {
            public OsuHitObjectLifetimeEntry(HitObject hitObject)
                : base(hitObject)
            {
                // Prevent past objects in idles states from remaining alive as their end times are skipped in non-frame-stable contexts.
                LifetimeEnd = HitObject.GetEndTime() + HitObject.HitWindows.WindowFor(HitResult.Miss);
            }

            protected override double InitialLifetimeOffset => ((OsuHitObject)HitObject).TimePreempt;
        }
    }
}
