// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System.Linq;
using osu.Framework.Allocation;
using osu.Framework.Bindables;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Containers;
using osu.Game.Online.API;
using osu.Game.Online.API.Requests;
using osu.Game.Online.API.Requests.Responses;
using osu.Game.Overlays.Team;
using osu.Game.Rulesets;
using osu.Game.Users;
using osuTK;

namespace osu.Game.Overlays
{
    /// <summary>
    /// TSG: a clan with its members.
    /// </summary>
    public partial class TeamOverlay : OnlineOverlay<TeamHeader>
    {
        [Resolved]
        private IAPIProvider api { get; set; } = null!;

        [Resolved]
        private IBindable<RulesetInfo> ruleset { get; set; } = null!;

        private GetTeamRequest? request;

        public TeamOverlay()
            : base(OverlayColourScheme.Pink)
        {
        }

        protected override TeamHeader CreateHeader() => new TeamHeader();

        public void ShowTeam(APITeam team)
        {
            request?.Cancel();
            Clear();
            Header.SetTeam(null);
            ScrollFlow.ScrollToStart();
            Show();
            Loading.Show();

            var forRuleset = ruleset.Value.OnlineID is >= 0 and <= 3 ? ruleset.Value : null;
            var teamRequest = request = new GetTeamRequest(team.Id, forRuleset);
            teamRequest.Success += found => Schedule(() =>
            {
                if (request == teamRequest)
                    display(found);
            });
            teamRequest.Failure += _ => Schedule(() =>
            {
                if (request == teamRequest)
                    Loading.Hide();
            });
            api.Queue(teamRequest);
        }

        private void display(APITeam team)
        {
            Header.SetTeam(team);
            Child = new FillFlowContainer
            {
                RelativeSizeAxes = Axes.X,
                AutoSizeAxes = Axes.Y,
                Direction = FillDirection.Full,
                Spacing = new Vector2(10),
                Padding = new MarginPadding { Horizontal = WaveOverlayContainer.HORIZONTAL_PADDING, Vertical = 20 },
                ChildrenEnumerable = team.Members.Select(member => new UserGridPanel(member) { Width = 290 }),
            };
            Loading.Hide();
        }

        protected override void Dispose(bool isDisposing)
        {
            request?.Cancel();
            base.Dispose(isDisposing);
        }
    }
}
