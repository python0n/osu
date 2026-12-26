// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using System.Linq;
using NUnit.Framework;
using osu.Game.Beatmaps;
using osu.Game.Online.API.Requests.Responses;
using osu.Game.Rulesets.Osu;
using osu.Game.Screens.Select;
using osu.Game.Tests.Database;

namespace osu.Game.Tests.Beatmaps
{
    /// <summary>
    /// TSG: a file older than the version on the server gets an update button instead of staying unknown forever.
    /// </summary>
    public class OlderVersionTest : RealmTest
    {
        [Test]
        public void TestOldFileCanBeUpdated() => check("Showdown", "Nattu", BeatmapOnlineStatus.None, local =>
        {
            Assert.That(local.OnlineID, Is.EqualTo(4049612));
            Assert.That(local.OnlineMD5Hash, Is.EqualTo("new"));
            Assert.That(local.MatchesOnlineVersion, Is.False);
            Assert.That(local.Status, Is.EqualTo(BeatmapOnlineStatus.None));
            Assert.That(local.BeatmapSet!.AllBeatmapsUpToDate, Is.False);
        });

        [TestCase("Showdown 1.2x", "Nattu", BeatmapOnlineStatus.None)]
        [TestCase("Showdown", "somebody else", BeatmapOnlineStatus.None)]
        [TestCase("Showdown", "Nattu", BeatmapOnlineStatus.LocallyModified)]
        public void TestOtherFilesStayAsTheyWere(string difficulty, string mapper, BeatmapOnlineStatus status) => check(difficulty, mapper, status, local =>
        {
            Assert.That(local.OnlineID, Is.EqualTo(-1));
            Assert.That(local.MatchesOnlineVersion, Is.True);
        });

        [Test]
        public void TestDifficultyAlreadyPresent() => check("Showdown", "Nattu", BeatmapOnlineStatus.None, local => Assert.That(local.OnlineID, Is.EqualTo(-1)), alreadyPresent: true);

        private void check(string difficulty, string mapper, BeatmapOnlineStatus status, Action<BeatmapInfo> assertions, bool alreadyPresent = false) => RunTestWithRealm((realm, _) =>
        {
            var ruleset = CreateRuleset();

            realm.Write(r =>
            {
                var managed = r.Add(ruleset, true);
                var set = new BeatmapSetInfo { OnlineID = 1955207 };

                BeatmapInfo create(string hash, int id) => new BeatmapInfo(managed, new BeatmapDifficulty(), new BeatmapMetadata { Author = { Username = mapper } })
                {
                    BeatmapSet = set,
                    DifficultyName = difficulty,
                    MD5Hash = hash,
                    OnlineID = id,
                    Status = status,
                };

                set.Beatmaps.Add(create("old", -1));
                if (alreadyPresent)
                    set.Beatmaps.Add(create("new", 4049612));
                r.Add(set);
            });

            var online = new APIBeatmapSet
            {
                OnlineID = 1955207,
                AuthorString = "Nattu",
                Status = BeatmapOnlineStatus.Loved,
                Beatmaps = new[]
                {
                    new APIBeatmap { OnlineID = 4049612, DifficultyName = "Showdown", Checksum = "new", RulesetID = new OsuRuleset().RulesetInfo.OnlineID, LastUpdated = DateTimeOffset.Now, Status = BeatmapOnlineStatus.Loved },
                    new APIBeatmap { OnlineID = 4325459, DifficultyName = "Extra Fight", Checksum = "extra", LastUpdated = DateTimeOffset.Now, Status = BeatmapOnlineStatus.Loved },
                },
            };

            // twice, because it runs again every time the map is selected.
            realm.Write(r => RealmPopulatingOnlineLookupSource.UpdateRealmBeatmapSet(r, online));
            realm.Write(r => RealmPopulatingOnlineLookupSource.UpdateRealmBeatmapSet(r, online));

            realm.Run(r => assertions(r.All<BeatmapInfo>().AsEnumerable().Single(b => b.MD5Hash == "old")));
        });
    }
}
