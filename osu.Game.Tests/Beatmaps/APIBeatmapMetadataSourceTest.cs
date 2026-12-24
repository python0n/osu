// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using NUnit.Framework;
using osu.Game.Beatmaps;
using osu.Game.Online.API;
using osu.Game.Online.API.Requests;

namespace osu.Game.Tests.Beatmaps
{
    [TestFixture]
    public class APIBeatmapMetadataSourceTest
    {
        [Test]
        public void TestOnlineIdKeptWhenServerDoesNotAnswer()
        {
            using var api = new DummyAPIAccess();
            api.HandleRequest = request =>
            {
                ((GetBeatmapRequest)request).TriggerFailure(new APIException("ServiceUnavailable", null));
                return true;
            };

            var beatmap = new BeatmapInfo { OnlineID = 123456, MD5Hash = "a" };
            var set = new BeatmapSetInfo(new[] { beatmap });
            beatmap.BeatmapSet = set;

            using var source = new APIBeatmapMetadataSource(api);
            Assert.That(source.TryLookup(beatmap, out var metadata), Is.False);
            Assert.That(metadata, Is.Null);
        }
    }
}
