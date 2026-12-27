// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using System.Collections.Generic;
using System.Linq;
using MessagePack;
using Newtonsoft.Json;
using osu.Game.Online.API;
using osu.Game.Rulesets.Scoring;
using osu.Game.Scoring;

namespace osu.Game.Online.Spectator
{
    [Serializable]
    [MessagePackObject]
    public class FrameHeader
    {
        /// <summary>
        /// The total score.
        /// </summary>
        [Key(0)]
        public long TotalScore { get; set; }

        /// <summary>
        /// The current accuracy of the score.
        /// </summary>
        [Key(1)]
        public double Accuracy { get; set; }

        /// <summary>
        /// The current combo of the score.
        /// </summary>
        [Key(2)]
        public int Combo { get; set; }

        /// <summary>
        /// The maximum combo achieved up to the current point in time.
        /// </summary>
        [Key(3)]
        public int MaxCombo { get; set; }

        /// <summary>
        /// Cumulative hit statistics.
        /// </summary>
        [Key(4)]
        public Dictionary<HitResult, int> Statistics { get; set; }

        /// <summary>
        /// Additional statistics that guides the score processor to calculate the correct score for this frame.
        /// </summary>
        [Key(5)]
        public ScoreProcessorStatistics ScoreProcessorStatistics { get; set; }

        /// <summary>
        /// The time at which this frame was received by the server.
        /// </summary>
        [Key(6)]
        public DateTimeOffset ReceivedTime { get; set; }

        /// <summary>
        /// The set of mods currently active.
        /// </summary>
        /// <remarks>
        /// This is sent to spectator as mods can change during a play - one relevant circumstance
        /// is the automatic activation of Touch Device mod when usage of touch devices is detected.
        /// </remarks>
        [Key(7)]
        public APIMod[] Mods { get; set; }

        /// <summary>
        /// The current total score without mod multipliers active.
        /// </summary>
        /// <remarks>
        /// Nullable for backwards compatibility with older clients that don't send this
        /// (server-side <see langword="null"/> is used to distinguish the lack of this data).
        /// can be made non-nullable 20261126
        /// </remarks>
        [Key(8)]
        public long? TotalScoreWithoutMods { get; set; }

        /// <summary>
        /// The list of time instants in the play at which the player paused the game.
        /// </summary>
        /// <remarks>
        /// Nullable for backwards compatibility with older clients that don't send this
        /// (server-side <see langword="null"/> is used to distinguish the lack of this data).
        /// can be made non-nullable 20261126
        /// </remarks>
        [Key(9)]
        public int[]? Pauses { get; set; }

        /// <summary>
        /// TSG: the total score as it is counted in stable, so that somebody who begins watching in the middle of a play sees the right one.
        /// </summary>
        [Key(10)]
        public long? StableScore { get; set; }

        /// <summary>
        /// TSG: health from 0 to 1, shown to players of stable. Null when it is not known.
        /// </summary>
        [Key(11)]
        public double? Health { get; set; }

        /// <summary>
        /// TSG: whether the player has already failed. In multiplayer the play goes on after that.
        /// </summary>
        [Key(12)]
        public bool? Failed { get; set; }

        /// <summary>
        /// TSG: whether the play is from stable. Such a header has no parts of sliders in <see cref="Statistics"/> and nothing for the score processor.
        /// </summary>
        [IgnoreMember]
        [JsonIgnore]
        public bool FromStable => StableScore != null && ScoreProcessorStatistics.MaximumBaseScore == 0;

        /// <summary>
        /// Construct header summary information from a point-in-time reference to a score which is actively being played.
        /// </summary>
        /// <param name="score">The score for reference.</param>
        /// <param name="statistics">The score processor statistics for the current point in time.</param>
        /// <param name="stableScore">The total score as it is counted in stable.</param>
        /// <param name="health">The health of the player.</param>
        public FrameHeader(ScoreInfo score, ScoreProcessorStatistics statistics, long? stableScore = null, HealthProcessor? health = null)
        {
            TotalScore = score.TotalScore;
            Accuracy = score.Accuracy;
            Combo = score.Combo;
            MaxCombo = score.MaxCombo;
            // copy for safety
            Statistics = new Dictionary<HitResult, int>(score.Statistics);
            Mods = score.APIMods.ToArray();
            TotalScoreWithoutMods = score.TotalScoreWithoutMods;
            Pauses = score.Pauses.ToArray();
            StableScore = stableScore;
            Health = health?.Health.Value;
            Failed = health?.HasFailed;

            ScoreProcessorStatistics = statistics;
        }

        [JsonConstructor]
        [SerializationConstructor]
        public FrameHeader(
            long totalScore,
            double accuracy,
            int combo,
            int maxCombo,
            Dictionary<HitResult, int> statistics,
            ScoreProcessorStatistics scoreProcessorStatistics,
            DateTimeOffset receivedTime,
            APIMod[] mods,
            long? totalScoreWithoutMods,
            int[]? pauses,
            long? stableScore = null,
            double? health = null,
            bool? failed = null)
        {
            TotalScore = totalScore;
            Accuracy = accuracy;
            Combo = combo;
            MaxCombo = maxCombo;
            Statistics = statistics;
            ScoreProcessorStatistics = scoreProcessorStatistics;
            ReceivedTime = receivedTime;
            Mods = mods;
            TotalScoreWithoutMods = totalScoreWithoutMods;
            Pauses = pauses;
            StableScore = stableScore;
            Health = health;
            Failed = failed;
        }
    }
}
