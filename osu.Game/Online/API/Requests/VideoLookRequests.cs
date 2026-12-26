// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System.Net.Http;
using Newtonsoft.Json;
using osu.Framework.IO.Network;
using osu.Game.Skinning;

namespace osu.Game.Online.API.Requests
{
    /// <summary>
    /// TSG: sends the skin for videos of replays. It is used after a <see cref="PostVideoLookRequest"/>.
    /// </summary>
    public class PutVideoSkinRequest : APIRequest
    {
        private readonly byte[] archive;

        public PutVideoSkinRequest(byte[] archive)
        {
            this.archive = archive;
        }

        protected override WebRequest CreateWebRequest()
        {
            var req = base.CreateWebRequest();
            req.Method = HttpMethod.Put;
            req.ContentType = @"application/octet-stream";
            req.Timeout = 300000;
            req.AddRaw(archive);
            return req;
        }

        protected override string Target => @"tsg/videos/skin";
    }

    /// <summary>
    /// TSG: sends the settings of the game which can be seen or heard in videos of replays.
    /// </summary>
    public class PostVideoLookRequest : APIRequest
    {
        private readonly VideoLook look;

        public PostVideoLookRequest(VideoLook look)
        {
            this.look = look;
        }

        protected override WebRequest CreateWebRequest()
        {
            var req = base.CreateWebRequest();
            req.Method = HttpMethod.Post;
            req.ContentType = @"application/json";
            req.AddRaw(JsonConvert.SerializeObject(look, new JsonSerializerSettings { NullValueHandling = NullValueHandling.Ignore }));
            return req;
        }

        protected override string Target => @"tsg/videos/look";
    }
}
