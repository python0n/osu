// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System.Collections.Generic;
using osu.Framework.IO.Network;
using osu.Game.Online.API.Requests.Responses;
using osu.Game.Rulesets;

namespace osu.Game.Online.API.Requests
{
    public class GetUserMostPlayedBeatmapsRequest : PaginatedAPIRequest<List<APIUserMostPlayedBeatmap>>
    {
        private readonly long userId;

        // what the profile is open in; TSG shows only plays from there.
        public IRulesetInfo? Ruleset { get; init; }
        public TsgVariant Variant { get; init; }

        public GetUserMostPlayedBeatmapsRequest(long userId, PaginationParameters pagination)
            : base(pagination)
        {
            this.userId = userId;
        }

        protected override WebRequest CreateWebRequest()
        {
            var req = base.CreateWebRequest();

            if (Ruleset != null)
                req.AddParameter("mode", Ruleset.ShortName);
            if (Variant != TsgVariant.Normal)
                req.AddParameter("variant", Variant.ToString().ToLowerInvariant());

            return req;
        }

        protected override string Target => $@"users/{userId}/beatmapsets/most_played";
    }
}
