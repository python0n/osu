// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System.Net.Http;
using Newtonsoft.Json;
using osu.Framework.IO.Network;

namespace osu.Game.Online.API.Requests
{
    /// <summary>
    /// An error of the game for the developers of TSG.
    /// </summary>
    public class PostClientErrorRequest : APIRequest
    {
        private readonly string report;

        /// <param name="report">A serialised <see cref="ClientErrorReport"/>.</param>
        public PostClientErrorRequest(string report)
        {
            this.report = report;
        }

        protected override WebRequest CreateWebRequest()
        {
            var req = base.CreateWebRequest();
            req.Method = HttpMethod.Post;
            req.ContentType = @"application/json";
            req.AddRaw(report);
            return req;
        }

        protected override string Target => @"client-errors";
    }

    public class ClientErrorReport
    {
        [JsonProperty(@"type")]
        public string Type = string.Empty;

        [JsonProperty(@"message")]
        public string Message = string.Empty;

        [JsonProperty(@"stack")]
        public string Stack = string.Empty;

        /// <summary>What the game was doing: map, mods, last lines of the log.</summary>
        [JsonProperty(@"context")]
        public string Context = string.Empty;

        [JsonProperty(@"version")]
        public string Version = string.Empty;

        [JsonProperty(@"system")]
        public string System = string.Empty;

        /// <summary>Whether the game could not go on.</summary>
        [JsonProperty(@"crash")]
        public bool Crash;
    }
}
