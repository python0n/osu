// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System.Collections.Generic;
using Newtonsoft.Json;

namespace osu.Game.Online.API.Requests.Responses
{
    /// <summary>
    /// TSG: how the player does in every skill with some mods, and maps for the chosen one.
    /// </summary>
    public class APITrainingPractice
    {
        /// <summary>Stars the player handles with these mods, null after too few plays.</summary>
        [JsonProperty(@"level")]
        public double? Level;

        /// <summary>The skill farthest behind the others, if there is one.</summary>
        [JsonProperty(@"weakest")]
        public string? Weakest;

        [JsonProperty(@"skills")]
        public List<Skill> Skills = new List<Skill>();

        [JsonProperty(@"chosen")]
        public ChosenSkill? Chosen;

        public class Skill
        {
            [JsonProperty(@"key")]
            public string Key = string.Empty;

            [JsonProperty(@"level")]
            public double? Level;

            /// <summary>Clean passes.</summary>
            [JsonProperty(@"plays")]
            public int Plays;

            /// <summary>Played today.</summary>
            [JsonProperty(@"minutes")]
            public int Minutes;
        }

        public class ChosenSkill
        {
            [JsonProperty(@"skill")]
            public string Skill = string.Empty;

            [JsonProperty(@"stars")]
            public double Stars;

            /// <summary>Only for skills where the speed of the notes matters more than stars.</summary>
            [JsonProperty(@"bpm")]
            public int? BPM;

            /// <summary>With stars, BPM, circle size and length as they are with the mods.</summary>
            [JsonProperty(@"maps")]
            public List<APITrainingPlan.Map> Maps = new List<APITrainingPlan.Map>();
        }
    }
}
