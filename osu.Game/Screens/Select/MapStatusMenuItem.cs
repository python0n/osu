// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System.Collections.Generic;
using System.Linq;
using osu.Framework.Extensions;
using osu.Framework.Extensions.LocalisationExtensions;
using osu.Framework.Graphics.Sprites;
using osu.Framework.Localisation;
using osu.Game.Beatmaps;
using osu.Game.Database;
using osu.Game.Graphics.UserInterface;
using osu.Game.Online.API;
using osu.Game.Online.API.Requests;
using osu.Game.Online.API.Requests.Responses;
using osu.Game.Online.Multiplayer;
using osu.Game.Overlays;
using osu.Game.Overlays.Notifications;

namespace osu.Game.Screens.Select
{
    /// <summary>
    /// TSG: opens a list of statuses a nominator can give to a map on the server.
    /// </summary>
    public class MapStatusMenuItem : OsuMenuItem
    {
        private static readonly BeatmapOnlineStatus[] statuses =
        {
            BeatmapOnlineStatus.Ranked,
            BeatmapOnlineStatus.Approved,
            BeatmapOnlineStatus.Qualified,
            BeatmapOnlineStatus.Loved,
            BeatmapOnlineStatus.Pending,
        };

        private MapStatusMenuItem(LocalisableString text)
            : base(text)
        {
        }

        /// <summary>
        /// Items for a single difficulty, none if the local user is not a nominator.
        /// </summary>
        public static IEnumerable<OsuMenuItem> ForDifficulty(BeatmapInfo beatmap, IAPIProvider api, RealmAccess realm, INotificationOverlay? notifications)
        {
            if (beatmap.OnlineID <= 0 || !canChange(api))
                yield break;

            int setId = beatmap.BeatmapSet?.OnlineID ?? 0;

            yield return create("Set a status for this difficulty", $"{beatmap.Metadata.GetDisplayTitle()} [{beatmap.DifficultyName}]",
                setId, beatmap.OnlineID, beatmap.Status, api, realm, notifications);
        }

        /// <summary>
        /// Items for all difficulties of a map, none if the local user is not a nominator.
        /// </summary>
        public static IEnumerable<OsuMenuItem> ForSet(BeatmapSetInfo beatmapSet, IAPIProvider api, RealmAccess realm, INotificationOverlay? notifications)
        {
            if (beatmapSet.OnlineID <= 0 || !canChange(api))
                yield break;

            var current = beatmapSet.Beatmaps.Select(b => b.Status).Distinct().ToArray();

            yield return create("Set a status for this map", beatmapSet.Metadata.GetDisplayTitle(),
                beatmapSet.OnlineID, null, current.Length == 1 ? current[0] : null, api, realm, notifications);
        }

        // the server checks it again, this only hides the menu from everybody else.
        private static bool canChange(IAPIProvider api) => api.LocalUser.Value is APIUser user && user.IsNominator;

        private static MapStatusMenuItem create(string text, string name, int setId, int? beatmapId, BeatmapOnlineStatus? current,
                                                IAPIProvider api, RealmAccess realm, INotificationOverlay? notifications)
        {
            return new MapStatusMenuItem(text)
            {
                Icon = FontAwesome.Solid.Tag,
                Items = statuses.Select(status => new OsuMenuItem(status.GetLocalisableDescription(), MenuItemType.Standard, () =>
                {
                    var request = new SetMapStatusRequest(setId, beatmapId, status);

                    request.Success += onlineSet =>
                    {
                        realm.WriteAsync(r => RealmPopulatingOnlineLookupSource.UpdateRealmBeatmapSet(r, onlineSet)).FireAndForget();
                        notifications?.Post(new SimpleNotification
                        {
                            Text = LocalisableString.Interpolate($"{name}: {status.GetLocalisableDescription()}"),
                            Icon = FontAwesome.Solid.Tag,
                        });

                        if (onlineSet.NotChanged.Length > 0)
                            notifications?.Post(new SimpleErrorNotification { Text = $"{onlineSet.NotChanged.Length} difficulties of {name} keep their old status, the server could not download them. Try again later." });
                    };
                    request.Failure += e => notifications?.Post(new SimpleErrorNotification
                    {
                        Text = $"The status of {name} was not changed: {e.Message}",
                    });

                    api.Queue(request);
                })
                {
                    Icon = status == current ? FontAwesome.Solid.Check : default,
                }).ToArray(),
            };
        }
    }
}
