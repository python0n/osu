// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System.Net.Http;
using osu.Framework.IO.Network;

namespace osu.Game.Online.API.Requests
{
    /// <summary>
    /// TSG: pins a score to the profile of the local user, or takes it off.
    /// </summary>
    public class PinScoreRequest : APIRequest
    {
        public readonly long ScoreID;
        public readonly bool Pin;

        public PinScoreRequest(long scoreID, bool pin)
        {
            ScoreID = scoreID;
            Pin = pin;
        }

        protected override WebRequest CreateWebRequest()
        {
            var req = base.CreateWebRequest();
            req.Method = Pin ? HttpMethod.Put : HttpMethod.Delete;
            return req;
        }

        protected override string Target => $@"scores/{ScoreID}/pin";
    }
}
