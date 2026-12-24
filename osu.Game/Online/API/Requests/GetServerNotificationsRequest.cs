// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System.Collections.Generic;
using osu.Game.Online.API.Requests.Responses;

namespace osu.Game.Online.API.Requests
{
    /// <summary>
    /// TSG: unread notifications from the website, oldest first.
    /// </summary>
    public class GetServerNotificationsRequest : APIRequest<List<APIServerNotification>>
    {
        protected override string Target => @"tsg/notifications";
    }
}
