// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using osu.Framework.Allocation;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Containers;
using osu.Framework.Graphics.UserInterface;
using osu.Framework.Testing;
using osu.Game.Beatmaps;
using osu.Game.Graphics.Cursor;
using osu.Game.Graphics.UserInterface;
using osu.Game.Online.API;
using osu.Game.Online.API.Requests;
using osu.Game.Online.API.Requests.Responses;
using osu.Game.Overlays;
using osu.Game.Overlays.BeatmapSet.Scores;
using osu.Game.Overlays.Profile.Sections.Ranks;
using osu.Game.Rulesets.Osu;
using osu.Game.Scoring;
using osu.Game.Users;
using osuTK.Input;

namespace osu.Game.Tests.Visual.Online
{
    public partial class TestSceneProfileScoreContextMenu : OsuManualInputManagerTestScene
    {
        private DummyAPIAccess dummyAPI => (DummyAPIAccess)API;

        private UserProfileOverlay profile = null!;

        private readonly List<bool> pins = new List<bool>();

        [Test]
        public void TestRightClickOnOwnScore()
        {
            AddStep("show own profile", () =>
            {
                pins.Clear();
                int own = dummyAPI.LocalUser.Value.Id;

                dummyAPI.HandleRequest = request =>
                {
                    switch (request)
                    {
                        case GetUserRequest user:
                            user.TriggerSuccess(new APIUser
                            {
                                Id = own,
                                Username = "Me",
                                PlayMode = "osu",
                                ProfileOrder = new[] { "top_ranks" },
                                ScoresBestCount = 1,
                                Statistics = new UserStatistics { IsRanked = true },
                            });
                            return true;

                        case GetUserScoresRequest scores:
                            scores.TriggerSuccess(new List<SoloScoreInfo> { createScore(own) });
                            return true;

                        case PinScoreRequest pin:
                            pins.Add(pin.Pin);
                            pin.TriggerSuccess();
                            return true;
                    }

                    return false;
                };

                profile = new UserProfileOverlay();

                Child = new DependencyProvidingContainer
                {
                    RelativeSizeAxes = Axes.Both,
                    CachedDependencies = new (Type, object)[] { (typeof(UserProfileOverlay), profile) },
                    Child = profile,
                };
            });

            AddStep("show it", () => profile.ShowUser(new APIUser { Id = dummyAPI.LocalUser.Value.Id }));

            AddUntilStep("sections loaded", () => profile.ChildrenOfType<PaginatedScoreContainer>().Any());
            AddUntilStep("scroll to a score", () =>
            {
                InputManager.MoveMouseTo(profile);
                InputManager.ScrollVerticalBy(-1);
                return profile.ChildrenOfType<DrawableProfileWeightedScore>().Any(s => s.IsLoaded && profile.ScreenSpaceDrawQuad.Contains(s.ScreenSpaceDrawQuad.Centre));
            });
            AddWaitStep("let it settle", 5);
            AddStep("right click", () =>
            {
                InputManager.MoveMouseTo(profile.ChildrenOfType<DrawableProfileWeightedScore>().First());
                InputManager.Click(MouseButton.Right);
            });
            AddUntilStep("menu with one item", () => profile.ChildrenOfType<DrawableOsuMenuItem>().Count(i => i.IsPresent), () => Is.EqualTo(1));
            AddStep("choose it", () =>
            {
                InputManager.MoveMouseTo(profile.ChildrenOfType<DrawableOsuMenuItem>().Single());
                InputManager.Click(MouseButton.Left);
            });
            AddUntilStep("pinned", () => pins, () => Is.EqualTo(new[] { true }));
        }

        [Test]
        public void TestRightClickInBeatmapOverlay()
        {
            var pinned = new List<long>();
            Container scores = null!;

            AddStep("show scores of a map", () =>
            {
                pinned.Clear();
                int own = dummyAPI.LocalUser.Value.Id;

                dummyAPI.HandleRequest = request =>
                {
                    if (request is not PinScoreRequest pin)
                        return false;

                    pinned.Add(pin.ScoreID);
                    pin.TriggerSuccess();
                    return true;
                };

                var overlay = new UserProfileOverlay();
                var table = new ScoreTable();

                Child = new DependencyProvidingContainer
                {
                    RelativeSizeAxes = Axes.Both,
                    CachedDependencies = new (Type, object)[]
                    {
                        (typeof(UserProfileOverlay), overlay),
                        (typeof(OverlayColourProvider), new OverlayColourProvider(OverlayColourScheme.Blue)),
                    },
                    Children = new Drawable[]
                    {
                        new OsuContextMenuContainer
                        {
                            RelativeSizeAxes = Axes.Both,
                            Child = scores = new Container
                            {
                                RelativeSizeAxes = Axes.Both,
                                Children = new Drawable[] { table, new DrawableTopScore(createScoreInfo(12, own)) { Y = 300 } },
                            },
                        },
                        overlay,
                    },
                };

                table.DisplayScores(new[] { createScoreInfo(10, own), createScoreInfo(11, own + 1) }, true);
            });

            AddUntilStep("loaded", () => scores.ChildrenOfType<ScoreTableRowBackground>().Count(r => r.IsLoaded), () => Is.EqualTo(2));

            pinWithMenu("own row", () => scores.ChildrenOfType<ScoreTableRowBackground>().First());
            AddUntilStep("row pinned", () => pinned, () => Is.EqualTo(new[] { 10L }));

            pinWithMenu("own card", () => scores.ChildrenOfType<DrawableTopScore>().Single());
            AddUntilStep("card pinned", () => pinned, () => Is.EqualTo(new[] { 10L, 12L }));

            AddStep("right click row of somebody else", () =>
            {
                InputManager.MoveMouseTo(scores.ChildrenOfType<ScoreTableRowBackground>().Last());
                InputManager.Click(MouseButton.Right);
            });
            AddWaitStep("wait", 3);
            AddAssert("no menu", () => menuState, () => Is.EqualTo(MenuState.Closed));
        }

        private MenuState menuState => this.ChildrenOfType<OsuContextMenu>().Single().State;

        private void pinWithMenu(string name, Func<Drawable> target)
        {
            AddStep($"right click {name}", () =>
            {
                InputManager.MoveMouseTo(target());
                InputManager.Click(MouseButton.Right);
            });
            AddUntilStep("menu open", () => menuState, () => Is.EqualTo(MenuState.Open));
            AddStep("choose it", () =>
            {
                InputManager.MoveMouseTo(this.ChildrenOfType<DrawableOsuMenuItem>().Single(i => i.IsPresent));
                InputManager.Click(MouseButton.Left);
            });
            AddUntilStep("menu closed", () => menuState, () => Is.EqualTo(MenuState.Closed));
        }

        private static ScoreInfo createScoreInfo(long id, int userId) => new ScoreInfo
        {
            OnlineID = id,
            User = new APIUser { Id = userId, Username = $"Player {userId}" },
            Ruleset = new OsuRuleset().RulesetInfo,
            BeatmapInfo = new BeatmapInfo(),
            Rank = ScoreRank.A,
            Accuracy = 0.98,
            TotalScore = 1000000,
            PP = 100,
            Ranked = true,
            Date = DateTimeOffset.Now,
        };

        private static SoloScoreInfo createScore(int userId) => new SoloScoreInfo
        {
            ID = 1,
            UserID = userId,
            Passed = true,
            PP = 100,
            Rank = ScoreRank.A,
            Accuracy = 0.98,
            EndedAt = DateTimeOffset.Now,
            Beatmap = new APIBeatmap
            {
                BeatmapSet = new APIBeatmapSet { Title = "Title", Artist = "Artist" },
                DifficultyName = "Extreme",
                Status = BeatmapOnlineStatus.Ranked,
            },
        };
    }
}
