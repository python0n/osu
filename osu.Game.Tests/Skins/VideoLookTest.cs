// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using Newtonsoft.Json;
using NUnit.Framework;
using osu.Framework.Allocation;
using osu.Framework.Audio;
using osu.Framework.Platform;
using osu.Game.Configuration;
using osu.Game.Database;
using osu.Game.Skinning;
using osu.Game.Tests.Resources;

namespace osu.Game.Tests.Skins
{
    public class VideoLookTest : ImportTest
    {
        [TestCase("hitcircle@2x.png", true)]
        [TestCase("skin.ini", true)]
        [TestCase("extra/cursor.png", true)]
        [TestCase("normal-hitnormal.wav", true)]
        [TestCase("ranking-panel.png", true)]
        [TestCase("Menu-Background.jpg", false)]
        [TestCase("taiko-bar-left.png", false)]
        [TestCase("mania/key1.png", true)]
        [TestCase("mania-key1.png", false)]
        [TestCase("MainHUDComponents.json", false)]
        [TestCase("readme.txt", false)]
        public void TestUsedFiles(string filename, bool used) => Assert.That(VideoLook.IsUsed(filename), Is.EqualTo(used));

        [Test]
        public Task TestSkinWithLayout() => run(async osu =>
        {
            var skins = osu.Dependencies.Get<SkinManager>();
            var config = osu.Dependencies.Get<OsuConfigManager>();
            var audio = osu.Dependencies.Get<AudioManager>();
            var realm = osu.Dependencies.Get<RealmAccess>();

            config.SetValue(OsuSetting.DimLevel, 0.8);
            config.SetValue(OsuSetting.HitsoundVolume, 0.5);
            audio.VolumeTrack.Value = 0.4;
            audio.VolumeSample.Value = 1;
            realm.Write(r =>
            {
                r.RemoveRange(r.All<RealmRulesetSetting>().Where(s => s.RulesetName == "osu"));
                // the same key twice happened in old databases
                foreach (string value in new[] { "True", "False" })
                    r.Add(new RealmRulesetSetting { RulesetName = "osu", Key = "SnakingOutSliders", Value = value });
            });

            // a built-in one has nothing to send
            var plain = VideoLook.Of(skins.CurrentSkin.Value, config, audio, realm);
            Assert.That(plain.HasSkin, Is.False);
            Assert.That(plain.PerformancePoints, Is.Null);
            Assert.That(JsonConvert.SerializeObject(plain, new JsonSerializerSettings { NullValueHandling = NullValueHandling.Ignore }), Does.Not.Contain("null").And.Not.Contain("pp_counter"));

            // the counters of a skin with a layout are known
            using (var stream = TestResources.OpenResource("Archives/modified-classic-20220723.osk"))
                skins.CurrentSkinInfo.Value = await skins.Import(new ImportTask(stream, "skin.osk"), new ImportParameters());
            var modified = VideoLook.Of(skins.CurrentSkin.Value, config, audio, realm);
            Assert.That(modified.UnstableRate, Is.False);
            Assert.That(modified.HitErrorMeter, Is.True);

            var archive = new MemoryStream();

            using (var zip = new ZipArchive(archive, ZipArchiveMode.Create, true))
            {
                foreach (string name in new[] { "hitcircle.png", "taiko-bar-left.png", "readme.txt", "extra/a.png" })
                    zip.CreateEntry(name).Open().Dispose();
            }

            archive.Position = 0;
            skins.CurrentSkinInfo.Value = await skins.Import(new ImportTask(archive, "mine.osk"), new ImportParameters());

            var look = VideoLook.Of(skins.CurrentSkin.Value, config, audio, realm);
            Assert.That(look.HasSkin);
            Assert.That(look.Dim, Is.EqualTo(0.8).Within(0.001));
            Assert.That(look.MusicVolume, Is.EqualTo(0.4).Within(0.001));
            Assert.That(look.HitsoundVolume, Is.EqualTo(0.5).Within(0.001));
            Assert.That(look.SnakingOut, Is.False);
            Assert.That(look.SnakingIn, Is.Null);

            using (var packed = new ZipArchive(new MemoryStream(VideoLook.Pack(skins.CurrentSkin.Value, skins))))
                Assert.That(packed.Entries.Select(e => e.FullName), Is.EquivalentTo(new[] { "hitcircle.png", "extra/a.png", "skin.ini" }));
        });

        private async Task run(System.Func<OsuGameBase, Task> action, [CallerMemberName] string name = @"")
        {
            using (HeadlessGameHost host = new CleanRunHeadlessGameHost(callingMethodName: name))
            {
                try
                {
                    await action(LoadOsuIntoHost(host));
                }
                finally
                {
                    host.Exit();
                }
            }
        }
    }
}
