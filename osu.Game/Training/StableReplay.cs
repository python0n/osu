// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using osu.Game.IO.Legacy;
using osu.Game.Scoring.Legacy;
using SharpCompress.Compressors.LZMA;

namespace osu.Game.Training
{
    /// <summary>
    /// A replay file of osu!(stable), only as much of it as the training center needs.
    /// It is read directly instead of with <see cref="LegacyScoreDecoder"/>, because no score is imported and
    /// folders with thousands of files have to be looked through quickly.
    /// </summary>
    public class StableReplay
    {
        public readonly record struct Frame(double Time, float X, float Y, int Keys);

        /// <summary>Easy, Half Time, Relax and Autopilot are another kind of playing, as on the website.</summary>
        private const int other_mods = 2 | 256 | 128 | 8192;

        public string Path { get; private init; } = string.Empty;
        public int Ruleset { get; private init; }
        public int Version { get; private init; }
        public string BeatmapHash { get; private init; } = string.Empty;
        public string Player { get; private init; } = string.Empty;
        public string Hash { get; private init; } = string.Empty;
        public int Misses { get; init; }
        public int TotalScore { get; private init; }
        public int MaxCombo { get; private init; }
        public int Mods { get; init; }
        public DateTimeOffset Date { get; private init; }

        /// <summary>Whether the training center counts plays like this one.</summary>
        public bool Usable => Ruleset == 0 && Version < LegacyScoreEncoder.FIRST_LAZER_VERSION && (Mods & other_mods) == 0
                              && isHash(BeatmapHash) && isHash(Hash) && Player.Length > 0;

        private static bool isHash(string value) => value.Length == 32 && value.All(char.IsAsciiHexDigitLower);

        /// <summary>Everything but the movement. Null when the file is not a replay.</summary>
        public static StableReplay? ReadHeader(string path)
        {
            try
            {
                using (var stream = File.OpenRead(path))
                using (var reader = new SerializationReader(stream))
                    return readHeader(path, reader);
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException or ArgumentException or FormatException)
            {
                return null;
            }
        }

        /// <summary>The movement of the player, in the time of the beatmap file.</summary>
        public IReadOnlyList<Frame> ReadFrames()
        {
            using (var stream = File.OpenRead(Path))
            using (var reader = new SerializationReader(stream))
            {
                readHeader(Path, reader);
                byte[]? compressed = reader.ReadByteArray();
                return compressed == null ? Array.Empty<Frame>() : ReadFrames(compressed);
            }
        }

        /// <summary>The movement as it is kept inside of a replay file.</summary>
        public static IReadOnlyList<Frame> ReadFrames(byte[] compressed) =>
            compressed.Length < 14 ? Array.Empty<Frame>() : parseFrames(decompress(compressed));

        private static StableReplay readHeader(string path, SerializationReader reader)
        {
            int ruleset = reader.ReadByte();
            int version = reader.ReadInt32();
            string? beatmap = reader.ReadString();
            string? player = reader.ReadString();
            string? hash = reader.ReadString();

            for (int i = 0; i < 5; i++)
                reader.ReadUInt16(); // 300, 100, 50, geki, katu

            int misses = reader.ReadUInt16();
            int score = reader.ReadInt32();
            int combo = reader.ReadUInt16();
            reader.ReadBoolean(); // full combo
            int mods = reader.ReadInt32();
            reader.ReadString(); // health
            DateTime date = reader.ReadDateTime();

            return new StableReplay
            {
                Path = path,
                Ruleset = ruleset,
                Version = version,
                BeatmapHash = beatmap ?? string.Empty,
                Player = player ?? string.Empty,
                Hash = hash ?? string.Empty,
                Misses = misses,
                TotalScore = score,
                MaxCombo = combo,
                Mods = mods,
                Date = new DateTimeOffset(date, TimeSpan.Zero),
            };
        }

        private static string decompress(byte[] data)
        {
            using (var stream = new MemoryStream(data))
            {
                byte[] properties = new byte[5];
                stream.ReadExactly(properties);
                byte[] size = new byte[8];
                stream.ReadExactly(size);

                using (var lzma = LzmaStream.Create(properties, stream, stream.Length - stream.Position, BitConverter.ToInt64(size)))
                using (var text = new StreamReader(lzma))
                    return text.ReadToEnd();
            }
        }

        private static List<Frame> parseFrames(string text)
        {
            var frames = new List<Frame>();
            long time = 0;

            foreach (string part in text.Split(','))
            {
                string[] fields = part.Split('|');

                if (fields.Length < 4 || fields[0] == "-12345") // the seed
                    continue;

                if (!long.TryParse(fields[0], NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out long delta)
                    || !float.TryParse(fields[1], NumberStyles.Float, CultureInfo.InvariantCulture, out float x)
                    || !float.TryParse(fields[2], NumberStyles.Float, CultureInfo.InvariantCulture, out float y)
                    || !float.TryParse(fields[3], NumberStyles.Float, CultureInfo.InvariantCulture, out float keys))
                    continue;

                time += delta;
                frames.Add(new Frame(time, x, y, (int)keys));
            }

            return frames;
        }
    }
}
