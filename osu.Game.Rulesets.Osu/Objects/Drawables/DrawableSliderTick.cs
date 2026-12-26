// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

#nullable disable

using osu.Framework.Allocation;
using osu.Framework.Graphics;
using osu.Game.Rulesets.Objects.Drawables;
using osuTK;
using osuTK.Graphics;
using osu.Framework.Graphics.Shapes;
using osu.Game.Skinning;
using osu.Framework.Graphics.Containers;

namespace osu.Game.Rulesets.Osu.Objects.Drawables
{
    public partial class DrawableSliderTick : DrawableOsuHitObject
    {
        public const double ANIM_DURATION = 150;

        public const float DEFAULT_TICK_SIZE = 16;

        public override bool HandlePositionalInput => false;
        public override bool PropagatePositionalInputSubTree => false;
        public override bool PropagateNonPositionalInputSubTree => false;

        protected DrawableSlider DrawableSlider => (DrawableSlider)ParentHitObject;

        protected override float SamplePlaybackPosition
        {
            get
            {
                if (DrawableSlider == null)
                    return base.SamplePlaybackPosition;

                var playfieldRect = DrawableSlider.Parent?.ScreenSpaceDrawQuad.AABBFloat ?? default;
                if (playfieldRect.Width <= 0)
                    return base.SamplePlaybackPosition;

                return (GetScreenSpacePosition().X - playfieldRect.X) / playfieldRect.Width;
            }
        }

        internal Vector2 BasePosition { get; private set; }

        internal SliderTickContainer TickContainer { get; set; }

        private SkinnableDrawable scaleContainer;
        private bool visualsSuspended;
        private bool visualTransformsDirty;

        protected override bool DeferStateTransforms => visualsSuspended;

        public DrawableSliderTick()
            : base(null)
        {
        }

        public DrawableSliderTick(SliderTick sliderTick)
            : base(sliderTick)
        {
        }

        [BackgroundDependencyLoader]
        private void load()
        {
            Size = OsuHitObject.OBJECT_DIMENSIONS;
            Origin = Anchor.Centre;

            // Pooled ticks defer visual construction and transforms until SliderTickContainer sees them near the viewport.
            if (IsInPool)
                visualsSuspended = true;
            else
                ensureVisualLoaded();

            ScaleBindable.BindValueChanged(scale =>
            {
                if (scaleContainer != null)
                    scaleContainer.Scale = new Vector2(scale.NewValue);
            });

            PositionBindable.BindValueChanged(_ => updateBasePosition());
        }

        private void updateBasePosition()
        {
            if (HitObject == null)
                return;

            Vector2 newBase = DrawableSlider != null
                ? HitObject.Position - DrawableSlider.HitObject.Position
                : HitObject.Position;

            if (BasePosition == newBase && Position == newBase)
                return;

            BasePosition = newBase;
            Position = newBase;
            TickContainer?.InvalidateVisibilityCache();
        }

        internal Vector2 GetScreenSpacePosition() => DrawableSlider != null
            ? DrawableSlider.ToScreenSpace(DrawableSlider.OriginPosition + BasePosition)
            : ToScreenSpace(OriginPosition);

        internal void ActivateVisual()
        {
            if (!visualsSuspended && scaleContainer != null)
                return;

            visualsSuspended = false;
            ensureVisualLoaded();

            if (IsLoaded && visualTransformsDirty)
            {
                visualTransformsDirty = false;
                RefreshStateTransforms();
            }
        }

        internal void DeactivateVisual() => visualsSuspended = true;

        internal void UpdateManagedResult() => UpdateResult(false);

        private void ensureVisualLoaded()
        {
            if (scaleContainer != null)
                return;

            AddInternal(scaleContainer = new SkinnableDrawable(new OsuSkinComponentLookup(OsuSkinComponents.SliderScorePoint), _ => new CircularContainer
            {
                Masking = true,
                Origin = Anchor.Centre,
                Size = new Vector2(DEFAULT_TICK_SIZE),
                BorderThickness = DEFAULT_TICK_SIZE / 4,
                BorderColour = Color4.White,
                Child = new Box
                {
                    RelativeSizeAxes = Axes.Both,
                    Colour = AccentColour.Value,
                    Alpha = 0.3f,
                }
            })
            {
                Anchor = Anchor.Centre,
                Origin = Anchor.Centre,
                Scale = new Vector2(ScaleBindable.Value),
            });
        }

        protected override void OnApply()
        {
            base.OnApply();

            updateBasePosition();
            visualTransformsDirty = false;
            visualsSuspended = IsInPool;
        }

        protected override void OnFree()
        {
            base.OnFree();

            TickContainer = null;
            visualTransformsDirty = false;
            visualsSuspended = IsInPool;
        }

        protected override void UpdateAfterChildren()
        {
            if (TickContainer == null)
                base.UpdateAfterChildren();
        }

        protected override void CheckForResult(bool userTriggered, double timeOffset) => DrawableSlider.SliderInputManager.TryJudgeNestedObject(this, timeOffset);

        protected override void UpdateDeferredState(ArmedState state)
        {
            visualTransformsDirty = true;

            switch (state)
            {
                case ArmedState.Hit:
                case ArmedState.Miss:
                    LifetimeEnd = HitStateUpdateTime + ANIM_DURATION;
                    break;
            }
        }

        protected override void UpdateInitialTransforms()
        {
            visualTransformsDirty = false;

            this.FadeOut().FadeIn(ANIM_DURATION);
            this.ScaleTo(0.5f).ScaleTo(1f, ANIM_DURATION * 4, Easing.OutElasticHalf);
        }

        protected override void UpdateHitStateTransforms(ArmedState state)
        {
            base.UpdateHitStateTransforms(state);

            switch (state)
            {
                case ArmedState.Idle:
                    this.Delay(HitObject.TimePreempt).FadeOut();
                    break;

                case ArmedState.Miss:
                    this.FadeOut(ANIM_DURATION, Easing.OutQuint);
                    break;

                case ArmedState.Hit:
                    this.FadeOut(ANIM_DURATION, Easing.OutQuint);
                    this.ScaleTo(Scale * 1.5f, ANIM_DURATION, Easing.Out);
                    break;
            }
        }
    }
}
