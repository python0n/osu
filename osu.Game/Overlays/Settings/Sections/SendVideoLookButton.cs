// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using System.Threading.Tasks;
using osu.Framework.Allocation;
using osu.Framework.Audio;
using osu.Framework.Graphics.Sprites;
using osu.Framework.Localisation;
using osu.Framework.Logging;
using osu.Game.Configuration;
using osu.Game.Database;
using osu.Game.Localisation;
using osu.Game.Online.API;
using osu.Game.Online.API.Requests;
using osu.Game.Overlays.Notifications;
using osu.Game.Skinning;

namespace osu.Game.Overlays.Settings.Sections
{
    /// <summary>
    /// TSG: videos of replays recorded by the server look like the game of this player after pressing it.
    /// </summary>
    public partial class SendVideoLookButton : SettingsButtonV2
    {
        /// <summary>The gateway takes at most this much.</summary>
        private const int max_size = 60 * 1024 * 1024;

        [Resolved]
        private SkinManager skins { get; set; } = null!;

        [Resolved]
        private OsuConfigManager config { get; set; } = null!;

        [Resolved]
        private AudioManager audio { get; set; } = null!;

        [Resolved]
        private RealmAccess realm { get; set; } = null!;

        [Resolved]
        private IAPIProvider api { get; set; } = null!;

        [Resolved]
        private INotificationOverlay? notifications { get; set; }

        [BackgroundDependencyLoader]
        private void load()
        {
            Text = TsgText.Of(@"Use this look in replay videos");
            TooltipText = TsgText.Of(@"Sends your skin and settings such as dim, volume and cursor to TSG. Videos of replays recorded on the website and by the Discord bot will look like your game.");
            Keywords = new[] { @"video", @"film", @"replay", @"danser" };
            Action = send;
        }

        private void send()
        {
            if (!api.IsLoggedIn)
            {
                say(TsgText.Of(@"Log in first."), true);
                return;
            }

            Enabled.Value = false;

            var skin = skins.CurrentSkin.Value;
            var look = VideoLook.Of(skin, config, audio, realm);

            Task.Run(async () =>
            {
                if (look.HasSkin)
                {
                    byte[] archive = VideoLook.Pack(skin, skins);

                    if (archive.Length > max_size)
                    {
                        finish(TsgText.Of(@"This skin is too big for videos."), true);
                        return;
                    }

                    await perform(new PutVideoSkinRequest(archive)).ConfigureAwait(false);
                }

                await perform(new PostVideoLookRequest(look)).ConfigureAwait(false);

                finish(look.HasSkin
                    ? TsgText.Of(@"New videos of replays will look like your game. You can change more on the website, in Videos.")
                    : TsgText.Of(@"Your settings are saved, but videos can't use built-in skins of lazer, so they will have the default one."), false);
            }).ContinueWith(t =>
            {
                Logger.Error(t.Exception, @"Look for videos was not sent");
                finish(TsgText.Of(@"It did not work, try again in a moment."), true);
            }, TaskContinuationOptions.OnlyOnFaulted);
        }

        private async Task perform(APIRequest request)
        {
            var done = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            request.Success += () => done.TrySetResult();
            request.Failure += e => done.TrySetException(e);
            api.Queue(request);
            await done.Task.ConfigureAwait(false);
        }

        private void finish(LocalisableString text, bool failed) => Schedule(() =>
        {
            Enabled.Value = true;
            say(text, failed);
        });

        private void say(LocalisableString text, bool failed)
        {
            if (failed)
                notifications?.Post(new SimpleErrorNotification { Text = text });
            else
                notifications?.Post(new SimpleNotification { Text = text, Icon = FontAwesome.Solid.Film });
        }
    }
}
