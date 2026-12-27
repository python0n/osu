// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

#nullable disable

using System.Collections.Generic;
using Newtonsoft.Json;
using osu.Game.Online.API.Requests.Responses;
using osu.Game.Users;

namespace osu.Game.Online.API.Requests
{
    public class GetTopUsersResponse : ResponseWithCursor
    {
        [JsonProperty("ranking")]
        public List<UserStatistics> Users;

        /// <summary>
        /// TSG: seasons of rankings with cheats, null for the other rankings.
        /// </summary>
        [JsonProperty("tsg_seasons")]
        public List<APISeason> Seasons;

        [JsonProperty("tsg_season")]
        public int? Season;
    }
}
