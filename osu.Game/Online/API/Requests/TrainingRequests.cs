// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using Newtonsoft.Json;
using osu.Framework.IO.Network;
using osu.Game.Online.API.Requests.Responses;

namespace osu.Game.Online.API.Requests
{
    /// <summary>
    /// TSG: the profile of the training center. With <c>ask</c> the website works it out again,
    /// and it is <see cref="APITrainingProfile.Ready"/> in an answer to a later request.
    /// </summary>
    public class GetTrainingProfileRequest : APIRequest<APITrainingProfile>
    {
        public readonly bool Ask;

        public GetTrainingProfileRequest(bool ask)
        {
            Ask = ask;
        }

        protected override string Target => Ask ? @"tsg/training?ask=true" : @"tsg/training";
    }

    /// <summary>
    /// TSG: exercises for today with maps for them.
    /// </summary>
    public class GetTrainingPlanRequest : APIRequest<APITrainingPlan>
    {
        public readonly IReadOnlyDictionary<string, (int Harder, int Seed)> Changes;

        /// <param name="changes">
        /// Exercises with other maps than the usual ones: from -10 to 10 how much harder they should be,
        /// and a number which gives the next maps of the day.
        /// </param>
        public GetTrainingPlanRequest(IReadOnlyDictionary<string, (int Harder, int Seed)> changes)
        {
            Changes = changes;
        }

        protected override string Target => $@"tsg/training/plan?{string.Join('&', Changes.Select(c => $@"change={c.Key}:{c.Value.Harder}:{c.Value.Seed}"))}";
    }

    /// <summary>
    /// TSG: levels of the player in every skill with these mods, and maps for the chosen skill.
    /// </summary>
    public class GetTrainingPracticeRequest : APIRequest<APITrainingPractice>
    {
        public readonly string? Skill;
        public readonly IReadOnlyList<string> Mods;
        public readonly int Harder;
        private readonly int seed;

        /// <param name="skill">Null for the levels alone.</param>
        /// <param name="mods">Acronyms from EZ, HD, HR and DT.</param>
        /// <param name="harder">From -20 to 20: how much harder, or faster, than usual the maps should be.</param>
        /// <param name="seed">Another number gives other maps.</param>
        public GetTrainingPracticeRequest(string? skill, IEnumerable<string> mods, int harder, int seed)
        {
            Skill = skill;
            Mods = mods.ToList();
            Harder = harder;
            this.seed = seed;
        }

        protected override string Target => $@"tsg/training/practice?harder={Harder}&seed={seed}{(Skill == null ? string.Empty : $@"&skill={Skill}")}{string.Concat(Mods.Select(m => $@"&mods={m}"))}";
    }

    /// <summary>
    /// TSG: ticks an exercise for today, or takes the tick back.
    /// </summary>
    public class PostTrainingTickRequest : APIRequest
    {
        public readonly string Exercise;
        public readonly bool Done;

        public PostTrainingTickRequest(string exercise, bool done)
        {
            Exercise = exercise;
            Done = done;
        }

        protected override WebRequest CreateWebRequest()
        {
            var req = base.CreateWebRequest();
            req.Method = HttpMethod.Post;
            req.ContentType = @"application/json";
            req.AddRaw(JsonConvert.SerializeObject(new { task = Exercise, done = Done }));
            return req;
        }

        protected override string Target => @"tsg/training/plan";
    }

    /// <summary>
    /// TSG: which replays from the computer of the player the server has already.
    /// </summary>
    public class GetTrainingPlaysRequest : APIRequest<GetTrainingPlaysRequest.KnownPlays>
    {
        protected override string Target => @"tsg/training/plays";

        public class KnownPlays
        {
            /// <summary>The first 16 characters of their hashes.</summary>
            [JsonProperty(@"replays")]
            public HashSet<string> Replays = new HashSet<string>();
        }
    }

    /// <summary>
    /// TSG: numbers from replays on the computer of the player, at most 200 at once.
    /// </summary>
    public class PostTrainingPlaysRequest : APIRequest<PostTrainingPlaysRequest.Answer>
    {
        public readonly IReadOnlyList<APITrainingPlay> Plays;

        public PostTrainingPlaysRequest(IReadOnlyList<APITrainingPlay> plays)
        {
            Plays = plays;
        }

        protected override WebRequest CreateWebRequest()
        {
            var req = base.CreateWebRequest();
            req.Method = HttpMethod.Post;
            req.ContentType = @"application/json";
            req.Timeout = 30000;
            req.AddRaw(JsonConvert.SerializeObject(new { plays = Plays }));
            return req;
        }

        protected override string Target => @"tsg/training/plays";

        public class Answer
        {
            [JsonProperty(@"saved")]
            public int Saved;

            /// <summary>Played on TSG, so the website had them already.</summary>
            [JsonProperty(@"on_server")]
            public int OnServer;
        }
    }

    /// <summary>
    /// TSG: replaces the playcount on the official server by months such as 2026-12.
    /// </summary>
    public class PutTrainingPlaycountsRequest : APIRequest
    {
        public readonly IReadOnlyDictionary<string, int> Plays;

        public PutTrainingPlaycountsRequest(IReadOnlyDictionary<string, int> plays)
        {
            Plays = plays;
        }

        protected override WebRequest CreateWebRequest()
        {
            var req = base.CreateWebRequest();
            req.Method = HttpMethod.Put;
            req.ContentType = @"application/json";
            req.AddRaw(JsonConvert.SerializeObject(new { plays = Plays }));
            return req;
        }

        protected override string Target => @"tsg/training/playcounts";
    }

    /// <summary>
    /// TSG: removes everything sent with <see cref="PostTrainingPlaysRequest"/>.
    /// </summary>
    public class DeleteTrainingPlaysRequest : APIRequest
    {
        protected override WebRequest CreateWebRequest()
        {
            var req = base.CreateWebRequest();
            req.Method = HttpMethod.Delete;
            return req;
        }

        protected override string Target => @"tsg/training/plays";
    }
}
