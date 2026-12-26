// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System.Collections.Generic;
using Newtonsoft.Json;

namespace osu.Game.Online.API.Requests.Responses
{
    /// <summary>
    /// TSG: exercises of the training center for today.
    /// </summary>
    public class APITrainingPlan
    {
        [JsonProperty(@"tasks")]
        public List<Task> Tasks = new List<Task>();

        public class Task
        {
            /// <summary>reach, small, stay or streams</summary>
            [JsonProperty(@"key")]
            public string Key = string.Empty;

            /// <summary>minutes or tries</summary>
            [JsonProperty(@"unit")]
            public string Unit = string.Empty;

            [JsonProperty(@"goal")]
            public int Goal;

            /// <summary>Played today on TSG.</summary>
            [JsonProperty(@"amount")]
            public int Amount;

            [JsonProperty(@"ticked")]
            public bool Ticked;

            /// <summary>The maps are chosen around this difficulty.</summary>
            [JsonProperty(@"stars")]
            public double Stars;

            /// <summary>And with streams around this speed, null when it does not matter.</summary>
            [JsonProperty(@"bpm_maps")]
            public int? BPM;

            [JsonProperty(@"maps")]
            public List<Map> Maps = new List<Map>();

            [JsonIgnore]
            public bool Done => Ticked || Amount >= Goal;
        }

        public class Map
        {
            [JsonProperty(@"id")]
            public int ID;

            [JsonProperty(@"set_id")]
            public int SetID;

            /// <summary>Only for maps of duels.</summary>
            [JsonProperty(@"md5")]
            public string Checksum = string.Empty;

            [JsonProperty(@"artist")]
            public string Artist = string.Empty;

            [JsonProperty(@"title")]
            public string Title = string.Empty;

            [JsonProperty(@"version")]
            public string DifficultyName = string.Empty;

            [JsonProperty(@"diff")]
            public double Stars;

            [JsonProperty(@"bpm")]
            public double BPM;

            [JsonProperty(@"cs")]
            public double CircleSize;

            /// <summary>In seconds.</summary>
            [JsonProperty(@"total_length")]
            public int Length;
        }
    }
}
