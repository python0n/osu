// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

#nullable disable

using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using osu.Framework.Allocation;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Primitives;
using osu.Framework.Graphics.Rendering;
using osu.Framework.Graphics.Rendering.Vertices;
using osu.Framework.Graphics.Shaders;
using osu.Framework.Graphics.Shaders.Types;
using osu.Framework.Graphics.Textures;
using osu.Framework.Graphics.Visualisation;
using osu.Framework.Input;
using osu.Framework.Input.Events;
using osu.Framework.Timing;
using osuTK;
using osuTK.Graphics;
using osuTK.Graphics.ES30;

namespace osu.Game.Rulesets.Osu.UI.Cursor
{
    [DrawVisualiserHidden]
    public partial class CursorTrail : Drawable, IRequireHighFrequencyMousePosition
    {
        /// <summary>
        /// When enabled, skips generating and drawing cursor trails whose texture is narrower than 5px (e.g. 1x1 blank legacy textures).
        /// </summary>
        public static volatile bool SkipTinyTrailTextures;

        private const int max_sprites = 2048;
        private const int max_sprites_mask = max_sprites - 1;

        /// <summary>
        /// An exponentiating factor to ease the trail fade.
        /// </summary>
        protected virtual float FadeExponent => 1.7f;

        /// <summary>
        /// The scale used on creation of a new trail part.
        /// </summary>
        public Vector2 NewPartScale { get; set; } = Vector2.One;

        /// <summary>
        /// The rotation (in degrees) to apply to trail parts when <see cref="AllowPartRotation"/> is <c>true</c>.
        /// </summary>
        public float PartRotation { get; set; }

        /// <summary>
        /// Whether to rotate trail parts based on the value of <see cref="PartRotation"/>.
        /// </summary>
        protected bool AllowPartRotation { get; set; }

        private Vector2 cursorScale = Vector2.One;

        public Vector2 CursorScale
        {
            get => cursorScale;
            set
            {
                cursorScale = value;
                Invalidate(Invalidation.DrawNode);
            }
        }

        /// <summary>
        /// The trail part texture origin.
        /// </summary>
        protected Anchor TrailOrigin
        {
            get => trailOrigin;
            set
            {
                trailOrigin = value;
                Invalidate(Invalidation.DrawNode);
            }
        }

        private readonly TrailPart[] parts = new TrailPart[max_sprites];
        private Anchor trailOrigin = Anchor.Centre;
        private long headSeq;
        private long tailSeq;
        private long timeResetVersion;
        private IShader shader;
        private double timeOffset;
        private float time;
        private bool wasSkippingTrail;

        private bool shouldSkipTrail => SkipTinyTrailTextures && texture != null && texture.DisplayWidth < 5 && texture.DisplayHeight < 5;

        public CursorTrail()
        {
            // as we are currently very dependent on having a running clock, let's make our own clock for the time being.
            Clock = new FramedClock();

            RelativeSizeAxes = Axes.Both;
        }

        [BackgroundDependencyLoader]
        private void load(IRenderer renderer, ShaderManager shaders)
        {
            texture ??= renderer.WhitePixel;
            shader = shaders.Load(@"CursorTrail", FragmentShaderDescriptor.TEXTURE);
        }

        protected override void LoadComplete()
        {
            base.LoadComplete();
            resetTime();
        }

        private Texture texture;

        public Texture Texture
        {
            get => texture;
            set
            {
                if (texture == value)
                    return;

                texture = value;
                Invalidate(Invalidation.DrawNode);
            }
        }

        /// <summary>
        /// The amount of time to fade the cursor trail pieces.
        /// </summary>
        protected virtual double FadeDuration => 300;

        public override bool IsPresent => true;

        protected override void Update()
        {
            base.Update();

            bool skip = shouldSkipTrail;

            if (skip != wasSkippingTrail)
            {
                wasSkippingTrail = skip;
                Invalidate(Invalidation.DrawNode);
            }

            if (skip)
            {
                lastPosition = null;
                headSeq = tailSeq;
                return;
            }

            const int fade_clock_reset_threshold = 1000000;

            time = (float)((Time.Current - timeOffset) / FadeDuration);
            if (time > fade_clock_reset_threshold)
                resetTime();

            if (headSeq < tailSeq)
            {
                while (headSeq < tailSeq && parts[(int)(headSeq & max_sprites_mask)].Time <= time)
                    headSeq++;

                Invalidate(Invalidation.DrawNode);
            }
        }

        private void resetTime()
        {
            for (long seq = headSeq; seq < tailSeq; ++seq)
                parts[(int)(seq & max_sprites_mask)].Time -= time;

            time = 0;
            timeOffset = Time.Current;
            timeResetVersion++;
        }

        /// <summary>
        /// Whether to interpolate mouse movements and add trail pieces at intermediate points.
        /// </summary>
        protected virtual bool InterpolateMovements => true;

        protected virtual float IntervalMultiplier => 1.0f;
        protected virtual bool AvoidDrawingNearCursor => false;

        private Vector2? lastPosition;
        private readonly InputResampler resampler = new InputResampler();

        public override bool ReceivePositionalInputAt(Vector2 screenSpacePos) => true;

        protected override bool OnMouseMove(MouseMoveEvent e)
        {
            AddTrail(e.ScreenSpaceMousePosition);
            return base.OnMouseMove(e);
        }

        protected void AddTrail(Vector2 position)
        {
            if (shouldSkipTrail)
                return;

            position = ToLocalSpace(position);

            if (InterpolateMovements)
            {
                if (!lastPosition.HasValue)
                {
                    lastPosition = position;
                    resampler.AddPosition(lastPosition.Value);
                    return;
                }

                foreach (Vector2 pos2 in resampler.AddPosition(position))
                {
                    Trace.Assert(lastPosition.HasValue);

                    Vector2 pos1 = lastPosition.Value;
                    Vector2 diff = pos2 - pos1;
                    float distance = diff.Length;
                    Vector2 direction = diff / distance;

                    float interval = Texture.DisplayWidth * CursorScale.X / 2.5f * IntervalMultiplier;
                    float stopAt = distance - (AvoidDrawingNearCursor ? interval : 0);

                    for (float d = interval; d < stopAt; d += interval)
                    {
                        lastPosition = pos1 + direction * d;
                        addPart(lastPosition.Value);
                    }
                }
            }
            else
            {
                lastPosition = position;
                addPart(lastPosition.Value);
            }
        }

        private void addPart(Vector2 localSpacePosition)
        {
            if (tailSeq - headSeq == max_sprites)
                headSeq++;

            int writeIndex = (int)(tailSeq & max_sprites_mask);

            parts[writeIndex].Position = localSpacePosition;
            parts[writeIndex].Time = time + 1;
            parts[writeIndex].Scale = NewPartScale;
            tailSeq++;

            Invalidate(Invalidation.DrawNode);
        }

        protected override DrawNode CreateDrawNode() => new TrailDrawNode(this);

        private struct TrailPart
        {
            public Vector2 Position;
            public float Time;
            public Vector2 Scale;
        }

        private class TrailDrawNode : DrawNode
        {
            protected new CursorTrail Source => (CursorTrail)base.Source;

            private IShader shader;
            private Texture texture;

            private float time;
            private float fadeExponent;
            private float angle;
            private Vector2 cursorScale;

            private readonly TrailPart[] parts = new TrailPart[max_sprites];
            private long syncedTailSeq;
            private long syncedTimeResetVersion = -1;
            private long drawHeadSeq;
            private long drawTailSeq;
            private Vector2 originPosition;

            private IVertexBatch<TexturedTrailVertex> vertexBatch;

            public TrailDrawNode(CursorTrail source)
                : base(source)
            {
            }

            public override void ApplyState()
            {
                base.ApplyState();

                if (Source.shouldSkipTrail)
                {
                    drawHeadSeq = 0;
                    drawTailSeq = 0;
                    return;
                }

                shader = Source.shader;
                texture = Source.texture;
                time = Source.time;
                fadeExponent = Source.FadeExponent;
                angle = Source.AllowPartRotation ? float.DegreesToRadians(Source.PartRotation) : 0;
                cursorScale = Source.cursorScale;

                originPosition = Vector2.Zero;

                if (Source.TrailOrigin.HasFlag(Anchor.x1))
                    originPosition.X = 0.5f;
                else if (Source.TrailOrigin.HasFlag(Anchor.x2))
                    originPosition.X = 1f;

                if (Source.TrailOrigin.HasFlag(Anchor.y1))
                    originPosition.Y = 0.5f;
                else if (Source.TrailOrigin.HasFlag(Anchor.y2))
                    originPosition.Y = 1f;

                long srcHead = Source.headSeq;
                long srcTail = Source.tailSeq;
                long srcResetVersion = Source.timeResetVersion;

                if (srcHead < srcTail)
                {
                    long copyStart = syncedTimeResetVersion != srcResetVersion || syncedTailSeq < srcHead
                        ? srcHead
                        : syncedTailSeq;

                    int countToCopy = (int)(srcTail - copyStart);

                    if (countToCopy > 0)
                    {
                        int startSlot = (int)(copyStart & max_sprites_mask);
                        int firstCopyLength = Math.Min(countToCopy, max_sprites - startSlot);
                        Array.Copy(Source.parts, startSlot, parts, startSlot, firstCopyLength);

                        int remaining = countToCopy - firstCopyLength;
                        if (remaining > 0)
                            Array.Copy(Source.parts, 0, parts, 0, remaining);
                    }
                }

                syncedTailSeq = srcTail;
                syncedTimeResetVersion = srcResetVersion;
                drawHeadSeq = srcHead;
                drawTailSeq = srcTail;
            }

            private IUniformBuffer<CursorTrailParameters> cursorTrailParameters;

            protected override void Draw(IRenderer renderer)
            {
                base.Draw(renderer);

                int partCount = (int)(drawTailSeq - drawHeadSeq);

                if (partCount == 0)
                    return;

                vertexBatch ??= renderer.CreateQuadBatch<TexturedTrailVertex>(max_sprites, 1);

                cursorTrailParameters ??= renderer.CreateUniformBuffer<CursorTrailParameters>();
                cursorTrailParameters.Data = cursorTrailParameters.Data with
                {
                    FadeClock = time,
                    FadeExponent = fadeExponent
                };

                shader.Bind();
                shader.BindUniformBlock("m_CursorTrailParameters", cursorTrailParameters);

                texture.Bind();

                RectangleF textureRect = texture.GetTextureRect();
                var unitTexRect = new Vector4(0, 0, 1, 1);

                float leftExtent = -texture.DisplayWidth * originPosition.X * cursorScale.X;
                float rightExtent = texture.DisplayWidth * (1 - originPosition.X) * cursorScale.X;
                float bottomExtent = texture.DisplayHeight * (1 - originPosition.Y) * cursorScale.Y;
                float topExtent = -texture.DisplayHeight * originPosition.Y * cursorScale.Y;

                var v0 = new TexturedTrailVertex
                {
                    TexturePosition = textureRect.BottomLeft,
                    TextureRect = unitTexRect,
                    Colour = DrawColourInfo.Colour.BottomLeft.Linear,
                };

                var v1 = new TexturedTrailVertex
                {
                    TexturePosition = textureRect.BottomRight,
                    TextureRect = unitTexRect,
                    Colour = DrawColourInfo.Colour.BottomRight.Linear,
                };

                var v2 = new TexturedTrailVertex
                {
                    TexturePosition = textureRect.TopRight,
                    TextureRect = unitTexRect,
                    Colour = DrawColourInfo.Colour.TopRight.Linear,
                };

                var v3 = new TexturedTrailVertex
                {
                    TexturePosition = textureRect.TopLeft,
                    TextureRect = unitTexRect,
                    Colour = DrawColourInfo.Colour.TopLeft.Linear,
                };

                renderer.PushLocalMatrix(DrawInfo.Matrix);

                int startSlot = (int)(drawHeadSeq & max_sprites_mask);

                if (angle == 0)
                {
                    for (int i = 0; i < partCount; i++)
                    {
                        ref readonly TrailPart part = ref parts[(startSlot + i) & max_sprites_mask];

                        if (part.Time <= time)
                            continue;

                        float px = part.Position.X;
                        float py = part.Position.Y;
                        float left = px + leftExtent * part.Scale.X;
                        float right = px + rightExtent * part.Scale.X;
                        float bottom = py + bottomExtent * part.Scale.Y;
                        float top = py + topExtent * part.Scale.Y;
                        float partTime = part.Time;

                        v0.Position = new Vector2(left, bottom);
                        v0.Time = partTime;
                        vertexBatch.Add(v0);

                        v1.Position = new Vector2(right, bottom);
                        v1.Time = partTime;
                        vertexBatch.Add(v1);

                        v2.Position = new Vector2(right, top);
                        v2.Time = partTime;
                        vertexBatch.Add(v2);

                        v3.Position = new Vector2(left, top);
                        v3.Time = partTime;
                        vertexBatch.Add(v3);
                    }
                }
                else
                {
                    float sin = MathF.Sin(angle);
                    float cos = MathF.Cos(angle);

                    float leftCos = leftExtent * cos;
                    float leftSin = leftExtent * sin;
                    float rightCos = rightExtent * cos;
                    float rightSin = rightExtent * sin;
                    float bottomCos = bottomExtent * cos;
                    float bottomSin = bottomExtent * sin;
                    float topCos = topExtent * cos;
                    float topSin = topExtent * sin;

                    for (int i = 0; i < partCount; i++)
                    {
                        ref readonly TrailPart part = ref parts[(startSlot + i) & max_sprites_mask];

                        if (part.Time <= time)
                            continue;

                        float px = part.Position.X;
                        float py = part.Position.Y;
                        float sx = part.Scale.X;
                        float sy = part.Scale.Y;

                        float dxLCos = leftCos * sx;
                        float dxLSin = leftSin * sx;
                        float dxRCos = rightCos * sx;
                        float dxRSin = rightSin * sx;
                        float dyBCos = bottomCos * sy;
                        float dyBSin = bottomSin * sy;
                        float dyTCos = topCos * sy;
                        float dyTSin = topSin * sy;
                        float partTime = part.Time;

                        v0.Position = new Vector2(px + dxLCos - dyBSin, py + dxLSin + dyBCos);
                        v0.Time = partTime;
                        vertexBatch.Add(v0);

                        v1.Position = new Vector2(px + dxRCos - dyBSin, py + dxRSin + dyBCos);
                        v1.Time = partTime;
                        vertexBatch.Add(v1);

                        v2.Position = new Vector2(px + dxRCos - dyTSin, py + dxRSin + dyTCos);
                        v2.Time = partTime;
                        vertexBatch.Add(v2);

                        v3.Position = new Vector2(px + dxLCos - dyTSin, py + dxLSin + dyTCos);
                        v3.Time = partTime;
                        vertexBatch.Add(v3);
                    }
                }

                renderer.PopLocalMatrix();

                vertexBatch.Draw();
                shader.Unbind();
            }

            protected override void Dispose(bool isDisposing)
            {
                base.Dispose(isDisposing);

                vertexBatch?.Dispose();
                cursorTrailParameters?.Dispose();
            }

            [StructLayout(LayoutKind.Sequential, Pack = 1)]
            private record struct CursorTrailParameters
            {
                public UniformFloat FadeClock;
                public UniformFloat FadeExponent;
                private readonly UniformPadding8 pad1;
            }
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct TexturedTrailVertex : IEquatable<TexturedTrailVertex>, IVertex
        {
            [VertexMember(2, VertexAttribPointerType.Float)]
            public Vector2 Position;

            [VertexMember(4, VertexAttribPointerType.Float)]
            public Color4 Colour;

            [VertexMember(2, VertexAttribPointerType.Float)]
            public Vector2 TexturePosition;

            [VertexMember(4, VertexAttribPointerType.Float)]
            public Vector4 TextureRect;

            [VertexMember(1, VertexAttribPointerType.Float)]
            public float Time;

            public bool Equals(TexturedTrailVertex other)
            {
                return Position.Equals(other.Position)
                       && TexturePosition.Equals(other.TexturePosition)
                       && Colour.Equals(other.Colour)
                       && Time.Equals(other.Time);
            }
        }
    }
}
