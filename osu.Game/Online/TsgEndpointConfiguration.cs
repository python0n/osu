// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

namespace osu.Game.Online
{
    public class TsgEndpointConfiguration : EndpointConfiguration
    {
        public TsgEndpointConfiguration()
        {
            // players only ever see the one website, the lazer host is just the API behind the client
            WebsiteUrl = @"https://osu.taksiegra.ovh";
            APIUrl = @"https://lazer.taksiegra.ovh";
            APIClientID = "5";
            APIClientSecret = @"878ddb93fd5e45a0bad21e5499cc649b4e8dba4e99f8928a8d4e614c8c424626";
            SpectatorUrl = @"https://lazer.taksiegra.ovh/spectator";
            MultiplayerUrl = @"https://lazer.taksiegra.ovh/multiplayer";
            MetadataUrl = @"https://lazer.taksiegra.ovh/metadata";
            BeatmapSubmissionServiceUrl = $@"{APIUrl}/api/v2/bss";
        }
    }
}