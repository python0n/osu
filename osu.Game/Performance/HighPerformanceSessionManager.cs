// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using System.Runtime;
using System.Threading;
using osu.Framework.Allocation;
using osu.Framework.Logging;

namespace osu.Game.Performance
{
    public class HighPerformanceSessionManager : IHighPerformanceSessionManager
    {
        /// <summary>
        /// When enabled, performs a non-blocking pre-play background GC before entering LowLatency mode and temporarily exits LowLatency while paused.
        /// </summary>
        public static volatile bool UseFullPrePlayGCAndPauseExit;

        public bool IsSessionActive => activeSessions > 0;

        private int activeSessions;
        private bool sessionPaused;

        private GCLatencyMode originalGCMode;

        public IDisposable BeginSession()
        {
            enterSession();
            return new InvokeOnDisposal<HighPerformanceSessionManager>(this, static m => m.exitSession());
        }

        public void PrepareSession()
        {
            if (!UseFullPrePlayGCAndPauseExit || activeSessions > 0)
                return;

            GC.Collect(GC.MaxGeneration, GCCollectionMode.Optimized, false, false);
        }

        public void SetSessionPaused(bool paused)
        {
            if (!UseFullPrePlayGCAndPauseExit || activeSessions <= 0)
            {
                sessionPaused = false;
                return;
            }

            if (sessionPaused == paused)
                return;

            sessionPaused = paused;

            if (paused)
            {
                restoreLatencyMode();
                GC.Collect(GC.MaxGeneration, GCCollectionMode.Optimized, false, false);
            }
            else
            {
                enterLowLatency();
            }
        }

        private void enterSession()
        {
            if (Interlocked.Increment(ref activeSessions) > 1)
            {
                Logger.Log($"High performance session requested ({activeSessions} running in total)");
                return;
            }

            Logger.Log("Starting high performance session");

            sessionPaused = false;
            enterLowLatency();
        }

        private void exitSession()
        {
            if (Interlocked.Decrement(ref activeSessions) > 0)
            {
                Logger.Log($"High performance session finished ({activeSessions} others remain)");
                return;
            }

            Logger.Log("Ending high performance session");

            sessionPaused = false;
            restoreLatencyMode();

            // No GC.Collect() as we were already collecting at a higher frequency in the old mode.
        }

        private void enterLowLatency()
        {
            originalGCMode = GCSettings.LatencyMode;
            GCSettings.LatencyMode = GCLatencyMode.LowLatency;

            // Without doing this, the new GC mode won't kick in until the next GC, which could be at a more noticeable point in time.
            // When pre-play background GC is enabled, use non-blocking Gen 0 collection so we never block on an in-flight background Gen 2 GC.
            if (UseFullPrePlayGCAndPauseExit)
                GC.Collect(0, GCCollectionMode.Forced, false);
            else
                GC.Collect(0);
        }

        private void restoreLatencyMode()
        {
            if (GCSettings.LatencyMode == GCLatencyMode.LowLatency)
                GCSettings.LatencyMode = originalGCMode;
        }
    }
}
