// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using System.Collections.Generic;
using System.Threading;
using osu.Framework.Allocation;
using osu.Framework.Audio.Mixing;
using osu.Framework.Audio.Sample;
using osu.Framework.Bindables;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Containers;
using osu.Framework.Lists;
using osu.Game.Audio;
using osu.Game.Rulesets.Objects.Drawables;
using osu.Game.Screens.Play;
using osu.Game.Skinning;

namespace osu.Game.Rulesets.UI
{
    /// <summary>
    /// Plays one-shot hit object samples at the playfield level without attaching audio drawable subtrees to every <see cref="DrawableHitObject"/>.
    /// </summary>
    internal partial class PlayfieldHitSamplePlayer : SkinReloadableDrawable
    {
        public override bool PropagatePositionalInputSubTree => false;
        public override bool PropagateNonPositionalInputSubTree => false;

        private readonly MixerAudioContainer audioContainer;
        private readonly IBindable<bool> samplePlaybackDisabled = new Bindable<bool>();

        private readonly Lock sampleLock = new Lock();
        private readonly HashSet<ISampleInfo> preloadedSamples = new HashSet<ISampleInfo>();
        private readonly Dictionary<ISampleInfo, ISample?> resolvedSamples = new Dictionary<ISampleInfo, ISample?>();

        [Resolved(CanBeNull = true)]
        private GameplayState? gameplayState { get; set; }

        internal int PlayedCount { get; private set; }

        public PlayfieldHitSamplePlayer()
        {
            InternalChild = audioContainer = new MixerAudioContainer();
        }

        [BackgroundDependencyLoader(true)]
        private void load(ISamplePlaybackDisabler? samplePlaybackDisabler)
        {
            if (samplePlaybackDisabler != null)
                samplePlaybackDisabled.BindTo(samplePlaybackDisabler.SamplePlaybackDisabled);
        }

        public void Preload(ISampleInfo sampleInfo)
        {
            bool added;

            lock (sampleLock)
                added = preloadedSamples.Add(sampleInfo);

            if (added && LoadState >= LoadState.Ready)
                getOrResolveSample(sampleInfo);
        }

        protected override void SkinChanged(ISkinSource skin)
        {
            base.SkinChanged(skin);

            List<ISample> oldSamples;
            ISampleInfo[] toPreload;

            lock (sampleLock)
            {
                oldSamples = new List<ISample>(resolvedSamples.Count);

                foreach (var sample in resolvedSamples.Values)
                {
                    if (sample != null)
                        oldSamples.Add(sample);
                }

                resolvedSamples.Clear();
                toPreload = new ISampleInfo[preloadedSamples.Count];
                preloadedSamples.CopyTo(toPreload);
            }

            foreach (var old in oldSamples)
                (old as IDisposable)?.Dispose();

            foreach (var info in toPreload)
                resolveAndCacheSample(skin, info);
        }

        public void Play(IEnumerable<HitSampleInfo> samples, double balance, double frequency = 1, int minimumSampleVolume = DrawableHitObject.MINIMUM_SAMPLE_VOLUME)
        {
            ICollection<HitSampleInfo>? sampleCollection = samples as ICollection<HitSampleInfo>;

            if (sampleCollection != null && sampleCollection.Count == 0)
            {
                gameplayState?.ApplySamples(Array.Empty<ISampleInfo>());
                return;
            }

            ISampleInfo[]? appliedArray = gameplayState != null && sampleCollection != null ? new ISampleInfo[sampleCollection.Count] : null;
            List<ISampleInfo>? appliedList = gameplayState != null && sampleCollection == null ? new List<ISampleInfo>() : null;
            int appliedIndex = 0;

            bool playbackDisabled = samplePlaybackDisabled.Value;

            if (!playbackDisabled)
                FlushPendingSkinChanges();

            double aggregateVolume = audioContainer.AggregateVolume.Value;

            foreach (var sampleInfo in samples)
            {
                if (appliedArray != null)
                    appliedArray[appliedIndex++] = sampleInfo;
                else
                    appliedList?.Add(sampleInfo);

                if (playbackDisabled)
                    continue;

                double volume = Math.Max(sampleInfo.Volume, minimumSampleVolume) / 100.0;
                if (aggregateVolume * volume <= 0)
                    continue;

                ISample? sample = getOrResolveSample(sampleInfo);
                if (sample == null)
                    continue;

                var channel = sample.GetChannel();
                audioContainer.AttachChannel(channel);
                channel.Volume.Value = volume;
                channel.Balance.Value = balance;

                if (frequency != 1)
                    channel.Frequency.Value = frequency;

                channel.Play();
                PoolableSkinnableSample.OnHitSample?.Invoke(sampleInfo, sample, aggregateVolume * volume, balance, frequency);
                PlayedCount++;
            }

            if (appliedArray != null)
                gameplayState!.ApplySamples(appliedArray);
            else if (appliedList != null)
                gameplayState!.ApplySamples(appliedList.Count == 0 ? Array.Empty<ISampleInfo>() : appliedList.ToArray());
        }

        private ISample? getOrResolveSample(ISampleInfo sampleInfo)
        {
            lock (sampleLock)
            {
                if (resolvedSamples.TryGetValue(sampleInfo, out var cached))
                    return cached;
            }

            return resolveAndCacheSample(CurrentSkin, sampleInfo);
        }

        private ISample? resolveAndCacheSample(ISkinSource? skin, ISampleInfo sampleInfo)
        {
            if (skin == null)
                return null;

            ISample? sample = skin.GetSample(sampleInfo);
            sample?.BindAdjustments(audioContainer);

            ISample? duplicateToDispose = null;

            lock (sampleLock)
            {
                if (resolvedSamples.TryGetValue(sampleInfo, out var existing))
                {
                    duplicateToDispose = sample;
                    sample = existing;
                }
                else
                {
                    resolvedSamples[sampleInfo] = sample;
                }
            }

            (duplicateToDispose as IDisposable)?.Dispose();
            return sample;
        }

        protected override void Dispose(bool isDisposing)
        {
            base.Dispose(isDisposing);

            lock (sampleLock)
            {
                foreach (var sample in resolvedSamples.Values)
                    (sample as IDisposable)?.Dispose();

                resolvedSamples.Clear();
            }
        }

        private partial class MixerAudioContainer : AudioContainer
        {
            private readonly WeakList<SampleChannel> playingChannels = new WeakList<SampleChannel>();
            private IAudioMixer? mixer;

            public void AttachChannel(SampleChannel channel)
            {
                playingChannels.Add(channel);
                mixer?.Add(channel);
            }

            protected override void OnMixerChanged(ValueChangedEvent<IAudioMixer> mixer)
            {
                base.OnMixerChanged(mixer);

                this.mixer = mixer.NewValue;

                foreach (var channel in playingChannels)
                {
                    mixer.OldValue?.Remove(channel);
                    mixer.NewValue?.Add(channel);
                }
            }
        }
    }
}
