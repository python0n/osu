// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using osu.Framework.IO.Stores;
using osu.Framework.Logging;

namespace osu.Game.Online
{
    public sealed class TrustedDomainOnlineStore : OnlineStore
    {
        protected override string GetLookupUrl(string url)
        {
            if (!Uri.TryCreate(url, UriKind.Absolute, out Uri? uri) || !isTrustedHost(uri.Host))
            {
                Logger.Log($@"Blocking resource lookup from external website: {url}", LoggingTarget.Network, LogLevel.Important);
                return string.Empty;
            }

            return url;
        }

        private static bool isTrustedHost(string host) =>
            host.EndsWith(@".ppy.sh", StringComparison.OrdinalIgnoreCase)
            || host.EndsWith(@".taksiegra.ovh", StringComparison.OrdinalIgnoreCase);
    }
}
