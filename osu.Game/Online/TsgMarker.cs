// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using osu.Framework.Logging;
using osu.Framework.Platform;

namespace osu.Game.Online
{
    public static class TsgMarker
    {
        public const string CLIENT_NAME = "tsg-lazer";
        public const string CLIENT_VERSION = "1.0.0";

        private const string marker_filename = "tsg";

        public static string Checksum()
        {
            byte[] hash = SHA256.HashData(Encoding.UTF8.GetBytes($"{CLIENT_NAME}:{CLIENT_VERSION}"));
            return Convert.ToHexString(hash).ToLowerInvariant();
        }

        public static void Write(Storage storage)
        {
            try
            {
                string checksum = Checksum();
                string contents = $"{{\"client\":\"{CLIENT_NAME}\",\"version\":\"{CLIENT_VERSION}\",\"checksum\":\"{checksum}\"}}";

                using (var stream = storage.CreateFileSafely(marker_filename))
                using (var writer = new StreamWriter(stream))
                    writer.Write(contents);

                Logger.Log($"[tsg] marker zapisany (checksum={checksum})");
            }
            catch (Exception e)
            {
                Logger.Error(e, "[tsg] nie udalo sie zapisac markera");
            }
        }
    }
}