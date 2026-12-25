// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System.IO;
using System.Text;
using NUnit.Framework;
using osu.Game.Training;

namespace osu.Game.Tests.Training
{
    [TestFixture]
    public class StableBeatmapsTest
    {
        [TestCase(20251115)]
        [TestCase(20210101)]
        [TestCase(20180101)]
        [TestCase(20130101)]
        public void TestFindsFilesInDatabase(int version)
        {
            var found = StableBeatmaps.ReadDatabase(createDatabase(version, @"1 artist - title", @"2 other\inner"), @"songs");

            Assert.That(found, Has.Count.EqualTo(2));
            Assert.That(found[new string('0', 32)], Is.EqualTo(Path.Combine(@"songs", @"1 artist - title", @"map.osu")));
            Assert.That(found[new string('1', 32)], Is.EqualTo(Path.Combine(@"songs", @"2 other", @"inner", @"map.osu")));
        }

        [Test]
        public void TestStaysInSongsFolder()
        {
            Assert.That(StableBeatmaps.ReadDatabase(createDatabase(20251115, @"..\outside", @"/etc"), @"songs"), Has.Count.LessThanOrEqualTo(1));
            Assert.That(StableBeatmaps.ReadDatabase(createDatabase(20251115, @"..", @"a\..\..\b"), @"songs"), Is.Empty);
        }

        [Test]
        public void TestDamagedDatabase()
        {
            byte[] whole = createDatabase(20251115, @"a", @"b").ToArray();
            Assert.That(() => StableBeatmaps.ReadDatabase(new MemoryStream(whole[..^200]), @"songs"), Throws.InstanceOf<IOException>());
        }

        private static MemoryStream createDatabase(int version, params string[] folders)
        {
            var stream = new MemoryStream();
            var writer = new BinaryWriter(stream, Encoding.UTF8);

            writer.Write(version);
            writer.Write(folders.Length);
            writer.Write(true);
            writer.Write(0L);
            text(@"player");
            writer.Write(folders.Length);

            for (int i = 0; i < folders.Length; i++)
            {
                if (version < 20191106) writer.Write(1234);
                for (int s = 0; s < 7; s++)
                    text(s == 3 ? null : new string('ż', 100));
                text(new string((char)('0' + i), 32));
                text(@"map.osu");
                writer.Write((byte)4);
                writer.Write(new byte[3 * 2 + 8]);
                writer.Write(new byte[version < 20140609 ? 4 : 16]);
                writer.Write(1.4);

                if (version >= 20140609)
                {
                    for (int r = 0; r < 4; r++)
                    {
                        writer.Write(r);
                        writer.Write(new byte[r * (version >= 20250107 ? 10 : 14)]);
                    }
                }

                writer.Write(new byte[3 * 4]);
                writer.Write(2);
                writer.Write(new byte[2 * 17]);
                writer.Write(new byte[3 * 4 + 4 + 2 + 4 + 1]);
                text(string.Empty);
                text(@"tags");
                writer.Write((short)0);
                text(null);
                writer.Write(new byte[1 + 8 + 1]);
                text(folders[i]);
                writer.Write(new byte[8 + 5]);
                if (version < 20140609) writer.Write((short)0);
                writer.Write(new byte[4 + 1]);
            }

            writer.Write(1);
            stream.Position = 0;
            return stream;

            void text(string? value)
            {
                writer.Write((byte)(value == null ? 0 : 0x0b));
                if (value != null) writer.Write(value);
            }
        }
    }
}
