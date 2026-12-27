// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using System.Collections.Generic;
using Newtonsoft.Json;

namespace osu.Game.Online.API.Requests.Responses
{
    /// <summary>
    /// A season of TSG!cheat or TSG!tilt. Everybody starts from zero in each of them.
    /// </summary>
    public class APISeason : IEquatable<APISeason>
    {
        [JsonProperty(@"number")]
        public int Number;

        [JsonProperty(@"starts_at")]
        public DateTimeOffset StartsAt;

        [JsonProperty(@"ends_at")]
        public DateTimeOffset EndsAt;

        /// <summary>
        /// Whether it is on now.
        /// </summary>
        [JsonProperty(@"now")]
        public bool Now;

        /// <summary>
        /// A season is over at midnight, so this is the day before.
        /// </summary>
        public DateTimeOffset LastDay => EndsAt.ToLocalTime().AddMinutes(-1);

        public bool Equals(APISeason? other) => other?.Number == Number;
        public override bool Equals(object? obj) => obj is APISeason other && Equals(other);

        // ReSharper disable once NonReadonlyMemberInGetHashCode
        public override int GetHashCode() => Number;
    }

    public class APITiltRanking
    {
        [JsonProperty(@"seasons")]
        public List<APISeason> Seasons = new List<APISeason>();

        [JsonProperty(@"season")]
        public int? Season;

        [JsonProperty(@"ranking")]
        public List<Entry> Ranking = new List<Entry>();

        public class Entry
        {
            [JsonProperty(@"user")]
            public APIUser User = new APIUser();

            [JsonProperty(@"nerves")]
            public int Nerves;

            [JsonProperty(@"won")]
            public int Won;

            [JsonProperty(@"lost")]
            public int Lost;
        }
    }
}
