// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System.Net.Http;
using Newtonsoft.Json;
using osu.Framework.IO.Network;
using osu.Game.Online.API.Requests.Responses;

namespace osu.Game.Online.API.Requests
{
    /// <summary>
    /// TSG: the duel of the player. The answer waits until something is newer than <c>known</c>,
    /// so it must not go through the queue of requests.
    /// </summary>
    public class GetDuelRequest : APIRequest<APIDuelState>
    {
        public readonly long Known;

        public GetDuelRequest(long known)
        {
            Known = known;
        }

        protected override WebRequest CreateWebRequest()
        {
            var req = base.CreateWebRequest();
            req.Timeout = 40000;
            return req;
        }

        protected override string Target => $@"tsg/duel?known={Known}";
    }

    public class GetDuelPlayerRequest : APIRequest<APIDuelPlayer>
    {
        protected override string Target => @"tsg/duel/me";
    }

    public class GetTiltRankingRequest : APIRequest<APITiltRanking>
    {
        private readonly int? season;

        /// <param name="season">The one which is on now when it is left out.</param>
        public GetTiltRankingRequest(int? season = null)
        {
            this.season = season;
        }

        protected override string Target => season == null ? @"tsg/duel/ranking" : $@"tsg/duel/ranking?season={season}";
    }

    public class JoinDuelRequest : APIRequest<APIDuelState>
    {
        public readonly bool WithProgram;

        public JoinDuelRequest(bool withProgram)
        {
            WithProgram = withProgram;
        }

        protected override WebRequest CreateWebRequest() => DuelMoveRequest.WithContent(base.CreateWebRequest(), new { program = WithProgram, together = true, rates = true });

        protected override string Target => @"tsg/duel";
    }

    /// <summary>
    /// TSG: out of the queue, or away from a finished duel.
    /// </summary>
    public class LeaveDuelRequest : APIRequest
    {
        protected override WebRequest CreateWebRequest()
        {
            var req = base.CreateWebRequest();
            req.Method = HttpMethod.Delete;
            return req;
        }

        protected override string Target => @"tsg/duel";
    }

    public class DuelMoveRequest : APIRequest<APIDuelState>
    {
        public readonly string Action;
        public readonly int Index;
        public readonly int? MapIndex;
        public readonly string Name;

        public DuelMoveRequest(string action, int index = 0, int? mapIndex = null, string name = "")
        {
            Action = action;
            Index = index;
            MapIndex = mapIndex;
            Name = name;
        }

        protected override WebRequest CreateWebRequest() => WithContent(base.CreateWebRequest(), new { action = Action, index = Index, target = MapIndex, name = Name });

        protected override string Target => @"tsg/duel/move";

        internal static WebRequest WithContent(WebRequest req, object content)
        {
            req.Method = HttpMethod.Post;
            req.ContentType = @"application/json";
            req.AddRaw(JsonConvert.SerializeObject(content));
            return req;
        }
    }

    public class DuelEmoteRequest : APIRequest
    {
        private readonly string name;

        public DuelEmoteRequest(string name)
        {
            this.name = name;
        }

        protected override WebRequest CreateWebRequest() => DuelMoveRequest.WithContent(base.CreateWebRequest(), new { name });

        protected override string Target => @"tsg/duel/emote";
    }

    /// <summary>
    /// TSG: one of the ghosts offered after a win over tsgsama.
    /// </summary>
    public class TakeGhostRequest : APIRequest<APIDuel.Story>
    {
        public readonly string Ghost;

        public TakeGhostRequest(string ghost)
        {
            Ghost = ghost;
        }

        protected override WebRequest CreateWebRequest() => DuelMoveRequest.WithContent(base.CreateWebRequest(), new { ghost = Ghost });

        protected override string Target => @"tsg/duel/ghost";
    }
}
