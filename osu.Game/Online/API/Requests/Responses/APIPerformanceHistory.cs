// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using Newtonsoft.Json;

namespace osu.Game.Online.API.Requests.Responses
{
    /// <summary>
    /// Total pp on consecutive days, sent only by the server of TSG.
    /// </summary>
    public class APIPerformanceHistory
    {
        [JsonProperty("start")]
        public DateTime? Start;

        [JsonProperty("pp")]
        public int[]? Values;
    }
}
