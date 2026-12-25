// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System.Collections.Generic;
using osu.Game.Beatmaps;

namespace osu.Game.Training
{
    /// <summary>Works out the numbers of the training center from a replay. They have to be the same as those of the website.</summary>
    public interface ITrainingMeasurer
    {
        /// <summary>
        /// The numbers of one play in the form the server keeps them, or null when the play is too short
        /// or the replay does not agree with what the game counted.
        /// </summary>
        string? Measure(IWorkingBeatmap beatmap, StableReplay replay, IReadOnlyList<StableReplay.Frame> frames);
    }
}
