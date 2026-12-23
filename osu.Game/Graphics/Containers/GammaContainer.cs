// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using osu.Framework.Allocation;
using osu.Framework.Bindables;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Containers;
using osu.Framework.Graphics.Rendering;
using osu.Framework.Graphics.Shaders;
using osu.Framework.Graphics.Shaders.Types;
using osu.Game.Configuration;
using osuTK;
using osuTK.Graphics;

namespace osu.Game.Graphics.Containers
{
    /// <summary>
    /// TSG: applies the gamma chosen in the settings to everything inside.
    /// With a gamma of 1 the contents are drawn directly to the screen, as if this container was not there.
    /// </summary>
    public partial class GammaContainer : Container, IBufferedDrawable
    {
        /// <summary>
        /// Whether a play is on the screen, for <see cref="OsuSetting.GammaOnlyInGameplay"/>.
        /// </summary>
        public readonly BindableBool InGameplay = new BindableBool();

        private readonly BufferedDrawNodeSharedData sharedData = new BufferedDrawNodeSharedData(pixelSnapping: true, clipToRootNode: true);

        private Bindable<float> gamma = null!;
        private Bindable<bool> onlyInGameplay = null!;

        /// <summary>
        /// The gamma which is applied right now.
        /// </summary>
        public float CurrentGamma { get; private set; } = 1;

        public IShader TextureShader { get; private set; } = null!;

        Color4 IBufferedDrawable.BackgroundColour => Color4.Black;

        DrawColourInfo? IBufferedDrawable.FrameBufferDrawColour => null;

        Vector2 IBufferedDrawable.FrameBufferScale => Vector2.One;

        [BackgroundDependencyLoader]
        private void load(OsuConfigManager config, ShaderManager shaders)
        {
            TextureShader = shaders.Load(VertexShaderDescriptor.TEXTURE_2, "TsgGamma");

            gamma = config.GetBindable<float>(OsuSetting.Gamma);
            onlyInGameplay = config.GetBindable<bool>(OsuSetting.GammaOnlyInGameplay);

            gamma.BindValueChanged(_ => updateGamma());
            onlyInGameplay.BindValueChanged(_ => updateGamma());
            InGameplay.BindValueChanged(_ => updateGamma(), true);
        }

        private void updateGamma()
        {
            float target = onlyInGameplay.Value && !InGameplay.Value ? 1 : gamma.Value;

            if (target == CurrentGamma)
                return;

            CurrentGamma = target;
            Invalidate(Invalidation.DrawNode);
        }

        protected override DrawNode CreateDrawNode() => new GammaContainerDrawNode(this, sharedData);

        protected override void Dispose(bool isDisposing)
        {
            base.Dispose(isDisposing);

            // nothing to free if the gamma has never been changed.
            if (sharedData.IsInitialised)
                sharedData.Dispose();
        }

        private class GammaContainerDrawNode : CompositeDrawableDrawNode
        {
            protected new GammaContainer Source => (GammaContainer)base.Source;

            private readonly FilterDrawNode filter;

            private bool active;

            public GammaContainerDrawNode(GammaContainer source, BufferedDrawNodeSharedData sharedData)
                : base(source)
            {
                filter = new FilterDrawNode(source, new ContentsDrawNode(source, this), sharedData);
            }

            public override void ApplyState()
            {
                base.ApplyState();

                active = Source.CurrentGamma != 1;

                if (active)
                    filter.ApplyState();
            }

            protected override void Draw(IRenderer renderer)
            {
                if (active)
                    DrawOther(filter, renderer);
                else
                    base.Draw(renderer);
            }

            protected override void DrawOpaqueInterior(IRenderer renderer)
            {
                // the contents go to a frame buffer first, they must not leave anything on the screen by themselves.
                if (active)
                    DrawOtherOpaqueInterior(filter, renderer);
                else
                    base.DrawOpaqueInterior(renderer);
            }

            private void drawContents(IRenderer renderer) => base.Draw(renderer);

            protected override void Dispose(bool isDisposing)
            {
                base.Dispose(isDisposing);
                filter.Dispose();
            }

            /// <summary>
            /// The contents of the container, without the filter.
            /// </summary>
            private class ContentsDrawNode : DrawNode
            {
                private readonly GammaContainerDrawNode parent;

                public ContentsDrawNode(GammaContainer source, GammaContainerDrawNode parent)
                    : base(source)
                {
                    this.parent = parent;
                }

                protected override void Draw(IRenderer renderer) => parent.drawContents(renderer);
            }
        }

        private class FilterDrawNode : BufferedDrawNode
        {
            protected new GammaContainer Source => (GammaContainer)base.Source;

            private float inverseGamma;
            private long version;

            private IUniformBuffer<GammaParameters>? parametersBuffer;

            public FilterDrawNode(GammaContainer source, DrawNode contents, BufferedDrawNodeSharedData sharedData)
                : base(source, contents, sharedData)
            {
            }

            public override void ApplyState()
            {
                base.ApplyState();
                inverseGamma = 1 / Source.CurrentGamma;
            }

            // The whole game is inside, there is always something new to draw.
            protected override long GetDrawVersion() => version = Math.Max(version + 1, Stopwatch.GetTimestamp());

            protected override void BindUniformResources(IShader shader, IRenderer renderer)
            {
                base.BindUniformResources(shader, renderer);

                parametersBuffer ??= renderer.CreateUniformBuffer<GammaParameters>();
                parametersBuffer.Data = new GammaParameters { InverseGamma = inverseGamma };
                shader.BindUniformBlock("m_TsgGammaParameters", parametersBuffer);
            }

            protected override void DrawContents(IRenderer renderer)
            {
                renderer.SetBlend(BlendingParameters.None);
                base.DrawContents(renderer);
            }

            protected override void Dispose(bool isDisposing)
            {
                base.Dispose(isDisposing);
                parametersBuffer?.Dispose();
            }

            [StructLayout(LayoutKind.Sequential, Pack = 1)]
            private record struct GammaParameters
            {
                public UniformFloat InverseGamma;
                private readonly UniformPadding12 pad1;
            }
        }
    }
}
