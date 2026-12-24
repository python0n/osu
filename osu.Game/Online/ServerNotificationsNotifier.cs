// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System.Collections.Generic;
using osu.Framework.Allocation;
using osu.Framework.Bindables;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Sprites;
using osu.Game.Online.API;
using osu.Game.Online.API.Requests;
using osu.Game.Online.API.Requests.Responses;
using osu.Game.Online.Notifications.WebSocket;
using osu.Game.Overlays;
using osu.Game.Overlays.Notifications;

namespace osu.Game.Online
{
    /// <summary>
    /// TSG: shows what is under the bell on the website, like a lost first place or a comment under a map.
    /// </summary>
    public partial class ServerNotificationsNotifier : Component
    {
        /// <summary>
        /// Sent by the server when there is something new. What it is has to be asked for, because the texts depend on the language of the game.
        /// </summary>
        public const string NEW_NOTIFICATIONS_EVENT = @"tsg.notifications";

        [Resolved]
        private IAPIProvider api { get; set; } = null!;

        [Resolved]
        private INotificationOverlay notifications { get; set; } = null!;

        [Resolved]
        private OsuGame? game { get; set; }

        private readonly IBindable<APIState> apiState = new Bindable<APIState>();

        private readonly HashSet<int> shown = new HashSet<int>();

        private GetServerNotificationsRequest? request;

        protected override void LoadComplete()
        {
            base.LoadComplete();

            api.NotificationsClient.MessageReceived += onMessage;

            apiState.BindTo(api.State);
            apiState.BindValueChanged(state =>
            {
                if (state.NewValue == APIState.Online)
                    Scheduler.AddOnce(fetch);
            }, true);
        }

        private void onMessage(SocketMessage message)
        {
            if (message.Event == NEW_NOTIFICATIONS_EVENT)
                Schedule(() => Scheduler.AddOnce(fetch));
        }

        private void fetch()
        {
            request?.Cancel();
            request = new GetServerNotificationsRequest();
            request.Success += received => Schedule(() =>
            {
                foreach (var notification in received)
                {
                    if (shown.Add(notification.ID))
                        notifications.Post(create(notification));
                }
            });

            api.Queue(request);
        }

        private Notification create(APIServerNotification notification) => new ServerNotification
        {
            Text = notification.Text,
            Icon = getIcon(notification.Type),
            WasRead = () => api.Queue(new MarkServerNotificationReadRequest(notification.ID)),
            Activated = () =>
            {
                if (notification.Url != null)
                    game?.HandleLink(notification.Url);

                return true;
            },
        };

        private static IconUsage getIcon(string type)
        {
            switch (type)
            {
                case @"first_place_lost":
                    return FontAwesome.Solid.Trophy;

                case @"map_comment":
                    return FontAwesome.Solid.Comment;

                case @"map_status":
                    return FontAwesome.Solid.Music;

                case @"replay_accepted":
                    return FontAwesome.Solid.CheckCircle;

                case @"replay_rejected":
                    return FontAwesome.Solid.TimesCircle;

                default:
                    return FontAwesome.Solid.Bell;
            }
        }

        protected override void Dispose(bool isDisposing)
        {
            base.Dispose(isDisposing);

            if (api != null!)
                api.NotificationsClient.MessageReceived -= onMessage;
        }

        private partial class ServerNotification : SimpleNotification
        {
            public required System.Action WasRead { get; init; }

            private bool reported;

            public ServerNotification()
            {
                Closed += report;
            }

            public override bool Read
            {
                get => base.Read;
                set
                {
                    base.Read = value;

                    if (value)
                        report();
                }
            }

            private void report()
            {
                if (reported)
                    return;

                reported = true;
                WasRead();
            }
        }
    }
}
