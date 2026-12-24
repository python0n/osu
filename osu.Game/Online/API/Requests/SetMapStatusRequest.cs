// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System.Net.Http;
using Newtonsoft.Json;
using osu.Framework.IO.Network;
using osu.Game.Beatmaps;
using osu.Game.Online.API.Requests.Responses;

namespace osu.Game.Online.API.Requests
{
    /// <summary>
    /// TSG: changes the status of a map on the server, of one difficulty or of the whole set. Only for nominators.
    /// The response is the set as it is after the change.
    /// </summary>
    public class SetMapStatusRequest : APIRequest<SetMapStatusRequest.Response>
    {
        public readonly int BeatmapSetID;
        public readonly int? BeatmapID;
        public readonly BeatmapOnlineStatus Status;

        public SetMapStatusRequest(int beatmapSetID, int? beatmapID, BeatmapOnlineStatus status)
        {
            BeatmapSetID = beatmapSetID;
            BeatmapID = beatmapID;
            Status = status;
        }

        protected override WebRequest CreateWebRequest()
        {
            var req = base.CreateWebRequest();
            req.Method = HttpMethod.Put;
            req.AddParameter(@"status", Status.ToString().ToLowerInvariant(), RequestParameterType.Query);
            // the server may have to download the files of the difficulties first.
            req.Timeout = 60000;
            return req;
        }

        public new class Response : APIBeatmapSet
        {
            /// <summary>
            /// IDs of difficulties the server failed to change.
            /// </summary>
            [JsonProperty(@"tsg_not_changed")]
            public int[] NotChanged { get; set; } = [];
        }

        protected override string Target => BeatmapID is int id ? $@"beatmaps/{id}/status" : $@"beatmapsets/{BeatmapSetID}/status";
    }
}
