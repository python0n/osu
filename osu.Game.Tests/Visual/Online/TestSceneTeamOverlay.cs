// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using System.Linq;
using NUnit.Framework;
using osu.Framework.Testing;
using osu.Game.Graphics.Sprites;
using osu.Game.Online.API;
using osu.Game.Online.API.Requests;
using osu.Game.Online.API.Requests.Responses;
using osu.Game.Overlays;
using osu.Game.Users;

namespace osu.Game.Tests.Visual.Online
{
    public partial class TestSceneTeamOverlay : OsuTestScene
    {
        private TeamOverlay overlay = null!;

        [SetUpSteps]
        public void SetUpSteps()
        {
            AddStep("set up", () =>
            {
                Child = overlay = new TeamOverlay();
                ((DummyAPIAccess)API).HandleRequest = req =>
                {
                    if (req is not GetTeamRequest teamRequest)
                        return false;

                    if (teamRequest.Lookup != "2")
                    {
                        teamRequest.TriggerFailure(new InvalidOperationException());
                        return true;
                    }

                    teamRequest.TriggerSuccess(new APITeam
                    {
                        Id = 2,
                        Name = "Taksiegrajejsi",
                        ShortName = "TSG",
                        CreatedAt = new DateTimeOffset(2025, 12, 27, 0, 0, 0, TimeSpan.Zero),
                        Leader = new APIUser { Id = 6, Username = "Grumman" },
                        Members = Enumerable.Range(3, 5).Select(i => new APIUser { Id = i, Username = $"Player {i}", CountryCode = CountryCode.PL }).ToArray(),
                        Statistics = new APITeamStatistics { PlayCount = 12345, RankedScore = 5_000_000_000, Performance = 32000, Rank = 1 },
                    });
                    return true;
                };
            });
        }

        [Test]
        public void TestClan()
        {
            AddStep("show", () => overlay.ShowTeam(new APITeam { Id = 2 }));
            AddUntilStep("all members shown", () => overlay.ChildrenOfType<UserGridPanel>().Count(), () => Is.EqualTo(5));
            AddAssert("name shown", () => overlay.ChildrenOfType<OsuSpriteText>().Any(t => t.Text == "Taksiegrajejsi"));
            AddStep("show one that is gone", () => overlay.ShowTeam(new APITeam { Id = 9 }));
            AddUntilStep("nobody shown", () => !overlay.ChildrenOfType<UserGridPanel>().Any());
        }
    }
}
