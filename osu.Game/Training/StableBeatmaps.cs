// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Threading;
using osu.Framework.Extensions;
using osu.Framework.Logging;
using osu.Game.IO.Legacy;

namespace osu.Game.Training
{
    /// <summary>
    /// Finds beatmap files of osu!(stable) by their hash. Only reads.
    /// </summary>
    public class StableBeatmaps
    {
        private readonly Dictionary<string, string> paths;

        private StableBeatmaps(Dictionary<string, string> paths)
        {
            this.paths = paths;
        }

        public int Count => paths.Count;

        public static StableBeatmaps Load(string databasePath, string songsPath, CancellationToken cancellationToken)
        {
            try
            {
                using (var stream = File.Open(databasePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                    return new StableBeatmaps(ReadDatabase(stream, songsPath));
            }
            catch (Exception e)
            {
                // a format we don't know, or no file at all: look into every beatmap instead
                Logger.Log($"osu!.db could not be used ({e.GetType().Name}: {e.Message}), looking through all beatmaps");
                return new StableBeatmaps(readFiles(songsPath, cancellationToken));
            }
        }

        /// <summary>The beatmap file, or null when it is not there or has changed since.</summary>
        public string? Find(string hash)
        {
            if (!paths.TryGetValue(hash, out string? path) || !File.Exists(path))
                return null;

            using (var stream = File.OpenRead(path))
                return stream.ComputeMD5Hash() == hash ? path : null;
        }

        private static Dictionary<string, string> readFiles(string songsPath, CancellationToken cancellationToken)
        {
            var found = new Dictionary<string, string>();
            if (!Directory.Exists(songsPath)) return found;

            var options = new EnumerationOptions { RecurseSubdirectories = true, IgnoreInaccessible = true, MatchCasing = MatchCasing.CaseInsensitive };

            foreach (string path in Directory.EnumerateFiles(songsPath, @"*.osu", options))
            {
                cancellationToken.ThrowIfCancellationRequested();

                try
                {
                    using (var stream = File.OpenRead(path))
                    using (var md5 = MD5.Create())
                        found[Convert.ToHexStringLower(md5.ComputeHash(stream))] = path;
                }
                catch (Exception e) when (e is IOException or UnauthorizedAccessException)
                {
                }
            }

            return found;
        }

        /// <summary>See https://github.com/ppy/osu/wiki/Legacy-database-file-structure</summary>
        internal static Dictionary<string, string> ReadDatabase(Stream stream, string songsPath)
        {
            var found = new Dictionary<string, string>();

            using (var reader = new SerializationReader(new BufferedStream(stream, 1 << 16)))
            {
                int version = reader.ReadInt32();
                reader.ReadInt32(); // folders
                reader.ReadBoolean();
                reader.ReadInt64();
                reader.ReadString();

                int amount = reader.ReadInt32();
                if (amount < 0 || amount > 10_000_000) throw new InvalidDataException(@"wrong amount of beatmaps");

                for (int i = 0; i < amount; i++)
                {
                    if (version < 20191106) reader.ReadInt32(); // length of this entry

                    for (int s = 0; s < 7; s++)
                        reader.ReadString(); // artist, title, both also in unicode, creator, difficulty, audio

                    string? hash = reader.ReadString();
                    string? file = reader.ReadString();
                    reader.ReadByte(); // status
                    skip(reader, 3 * 2 + 8); // objects, last change

                    // AR, CS, HP, OD
                    skip(reader, version < 20140609 ? 4 : 4 * 4);
                    skip(reader, 8); // slider velocity

                    if (version >= 20140609)
                    {
                        // star ratings with mods, for every ruleset: {0x08, int, 0x0d, double} or since 2025 {0x08, int, 0x0c, float}
                        for (int r = 0; r < 4; r++)
                            skip(reader, reader.ReadInt32() * (version >= 20250107 ? 10L : 14L));
                    }

                    skip(reader, 3 * 4); // times
                    skip(reader, reader.ReadInt32() * 17L); // timing points
                    skip(reader, 3 * 4 + 4 + 2 + 4 + 1); // ids, grades, offset, stacking, ruleset
                    reader.ReadString(); // source
                    reader.ReadString(); // tags
                    skip(reader, 2); // online offset
                    reader.ReadString(); // font of the title
                    skip(reader, 1 + 8 + 1); // unplayed, last played, osz2
                    string? folder = reader.ReadString();
                    skip(reader, 8 + 5); // last check, options
                    if (version < 20140609) skip(reader, 2);
                    skip(reader, 4 + 1); // last change, mania speed

                    if (hash?.Length != 32 || string.IsNullOrEmpty(file) || folder == null) continue;

                    // written by Windows, but the game may run somewhere else
                    string[] parts = folder.Split('\\', '/').Append(file).ToArray();
                    if (parts.Any(p => p == @".." || Path.IsPathRooted(p))) continue;

                    found[hash] = Path.Combine(parts.Prepend(songsPath).ToArray());
                }
            }

            return found;
        }

        private static void skip(BinaryReader reader, long bytes)
        {
            if (bytes < 0 || bytes > 100_000_000) throw new InvalidDataException(@"wrong length");

            while (bytes > 0)
            {
                int read = reader.ReadBytes((int)Math.Min(bytes, 4096)).Length;
                if (read == 0) throw new EndOfStreamException();

                bytes -= read;
            }
        }
    }
}
