// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using osu.Framework.Allocation;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Containers;
using osu.Framework.Testing;
using osu.Game.Online;
using osu.Game.Online.API;
using osu.Game.Online.API.Requests;
using osu.Game.Online.API.Requests.Responses;
using osu.Game.Online.Notifications.WebSocket;
using osu.Game.Overlays;
using osu.Game.Overlays.Notifications;

namespace osu.Game.Tests.Visual.Online
{
    public partial class TestSceneServerNotifications : OsuTestScene
    {
        private DummyAPIAccess dummyAPI => (DummyAPIAccess)API;

        private NotificationOverlay notifications = null!;

        private List<APIServerNotification> unread = null!;
        private int readRequests;

        [SetUpSteps]
        public void SetUpSteps()
        {
            AddStep("set up", () =>
            {
                readRequests = 0;
                unread = new List<APIServerNotification>
                {
                    new APIServerNotification { ID = 1, Type = "first_place_lost", Text = "Somebody took your #1 on A - B [C].", Url = "https://osu.taksiegra.ovh/b/1" },
                };

                dummyAPI.HandleRequest = request =>
                {
                    switch (request)
                    {
                        case GetServerNotificationsRequest get:
                            get.TriggerSuccess(unread.ToList());
                            return true;

                        case MarkServerNotificationReadRequest read:
                            readRequests++;
                            read.TriggerSuccess();
                            return true;
                    }

                    return false;
                };

                notifications = new NotificationOverlay { Anchor = Anchor.TopRight, Origin = Anchor.TopRight };

                Child = new DependencyProvidingContainer
                {
                    RelativeSizeAxes = Axes.Both,
                    CachedDependencies = new (System.Type, object)[] { (typeof(INotificationOverlay), notifications) },
                    Children = new Drawable[] { notifications, new ServerNotificationsNotifier() },
                };
            });
        }

        [Test]
        public void TestShownOnceAndMarkedAsRead()
        {
            AddUntilStep("one shown", () => shownCount(), () => Is.EqualTo(1));

            AddStep("server has another", () =>
            {
                unread.Add(new APIServerNotification { ID = 2, Type = "map_comment", Text = "Somebody commented on your map." });
                ((DummyNotificationsClient)dummyAPI.NotificationsClient).Receive(new SocketMessage { Event = ServerNotificationsNotifier.NEW_NOTIFICATIONS_EVENT });
            });
            AddUntilStep("two shown", () => shownCount(), () => Is.EqualTo(2));
            AddAssert("nothing read yet", () => readRequests, () => Is.EqualTo(0));

            AddStep("close all", () => notifications.ChildrenOfType<SimpleNotification>().ToList().ForEach(n => n.Close(false)));
            AddUntilStep("both marked as read once", () => readRequests, () => Is.EqualTo(2));
        }

        private int shownCount() => notifications.AllNotifications.OfType<SimpleNotification>().Count();
    }
}
