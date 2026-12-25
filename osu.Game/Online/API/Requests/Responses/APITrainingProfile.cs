// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System.Collections.Generic;
using Newtonsoft.Json;

namespace osu.Game.Online.API.Requests.Responses
{
    /// <summary>
    /// TSG: what the website worked out for the training center.
    /// </summary>
    public class APITrainingProfile
    {
        /// <summary>Whether it already includes everything sent before it was asked for.</summary>
        [JsonProperty(@"ready")]
        public bool Ready;

        /// <summary>Plays counted from the computer of the player.</summary>
        [JsonProperty(@"imported")]
        public int Imported;

        /// <summary>Playcount on the official server by months such as 2026-12, typed in by the player.</summary>
        [JsonProperty(@"playcounts")]
        public Dictionary<string, int> Playcounts = new Dictionary<string, int>();

        [JsonProperty(@"profile")]
        public TrainingNumbers? Profile;

        public class TrainingNumbers
        {
            [JsonProperty(@"plays")]
            public int Plays;

            [JsonProperty(@"recentPlays")]
            public int RecentPlays;

            /// <summary>Empty when there are too few plays to say anything.</summary>
            [JsonProperty(@"numbers")]
            public List<Number> Numbers = new List<Number>();

            [JsonProperty(@"tips")]
            public List<Tip> Tips = new List<Tip>();

            [JsonProperty(@"periods")]
            public List<Period> Periods = new List<Period>();

            /// <summary>Whether the hits were spread the same in all periods while the aim changed.</summary>
            [JsonProperty(@"steady")]
            public bool Steady;

            /// <summary>Null when there are too few months to compare.</summary>
            [JsonProperty(@"amount")]
            public Amount? Amount;
        }

        /// <summary>
        /// A part of the history with similar aim. Months are written as 2026-12.
        /// </summary>
        public class Period
        {
            [JsonProperty(@"from")]
            public string From = string.Empty;

            [JsonProperty(@"to")]
            public string To = string.Empty;

            [JsonProperty(@"short")]
            public double Short;

            [JsonProperty(@"spread")]
            public double Spread;

            [JsonProperty(@"miss")]
            public double Miss;

            /// <summary>On average in a month.</summary>
            [JsonProperty(@"tries")]
            public int Tries;
        }

        /// <summary>
        /// Months with more playing against months with less of it.
        /// </summary>
        public class Amount
        {
            [JsonProperty(@"less")]
            public int Less;

            [JsonProperty(@"more")]
            public int More;

            [JsonProperty(@"lessShort")]
            public double LessShort;

            [JsonProperty(@"moreShort")]
            public double MoreShort;

            /// <summary>Whether the difference is too small to mean anything.</summary>
            [JsonProperty(@"same")]
            public bool Same;
        }

        public class Number
        {
            [JsonProperty(@"key")]
            public string Key = string.Empty;

            [JsonProperty(@"value")]
            public double Value;

            /// <summary>What the middle player of the server has.</summary>
            [JsonProperty(@"server")]
            public double? Server;
        }

        public class Tip
        {
            [JsonProperty(@"key")]
            public string Key = string.Empty;

            [JsonProperty(@"value")]
            public double Value;

            [JsonProperty(@"goal")]
            public double Goal;

            [JsonProperty(@"once")]
            public double Once;

            [JsonProperty(@"more")]
            public double More;

            /// <summary>The best time of the player, when it was better than now.</summary>
            [JsonProperty(@"best")]
            public Period? Best;
        }
    }

    /// <summary>
    /// TSG: one play counted by <see cref="osu.Game.Training.TrainingImporter"/>.
    /// </summary>
    public class APITrainingPlay
    {
        [JsonProperty(@"replay")]
        public string Replay = string.Empty;

        [JsonProperty(@"map_md5")]
        public string BeatmapHash = string.Empty;

        [JsonProperty(@"played_at")]
        public long PlayedAt;

        [JsonProperty(@"score")]
        public int Score;

        [JsonProperty(@"max_combo")]
        public int MaxCombo;

        [JsonProperty(@"misses")]
        public int Misses;

        /// <summary>Null for a play that can not be used, so that it is not counted again next time.</summary>
        [JsonProperty(@"data")]
        public string? Data;
    }
}
