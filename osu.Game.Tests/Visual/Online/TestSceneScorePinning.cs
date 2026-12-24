// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using osu.Framework.Allocation;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Containers;
using osu.Framework.Testing;
using osu.Game.Beatmaps;
using osu.Game.Online.API;
using osu.Game.Online.API.Requests;
using osu.Game.Online.API.Requests.Responses;
using osu.Game.Overlays;
using osu.Game.Overlays.Profile.Sections.Ranks;
using osu.Game.Scoring;

namespace osu.Game.Tests.Visual.Online
{
    public partial class TestSceneScorePinning : OsuTestScene
    {
        private DummyAPIAccess dummyAPI => (DummyAPIAccess)API;

        private readonly List<(long id, bool pin)> requests = new List<(long, bool)>();

        private FillFlowContainer scores = null!;

        [Cached]
        private readonly OverlayColourProvider colourProvider = new OverlayColourProvider(OverlayColourScheme.Pink);

        [SetUpSteps]
        public void SetUpSteps()
        {
            AddStep("set up", () =>
            {
                requests.Clear();
                dummyAPI.HandleRequest = request =>
                {
                    if (request is not PinScoreRequest pin)
                        return false;

                    requests.Add((pin.ScoreID, pin.Pin));
                    pin.TriggerSuccess();
                    return true;
                };

                int own = dummyAPI.LocalUser.Value.Id;

                var overlay = new UserProfileOverlay();

                Child = new DependencyProvidingContainer
                {
                    RelativeSizeAxes = Axes.Both,
                    CachedDependencies = new (Type, object)[] { (typeof(UserProfileOverlay), overlay) },
                    Children = new Drawable[]
                    {
                        scores = new FillFlowContainer
                        {
                            RelativeSizeAxes = Axes.X,
                            AutoSizeAxes = Axes.Y,
                            Children = new[]
                            {
                                // the same score in two sections, one of somebody else and one that was failed.
                                new DrawableProfileScore(createScore(1, own)),
                                new DrawableProfileScore(createScore(1, own)),
                                new DrawableProfileScore(createScore(2, own + 1)),
                                new DrawableProfileScore(createScore(3, own, false)),
                            },
                        },
                        overlay,
                    },
                };
            });
        }

        [Test]
        public void TestPinAndUnpin()
        {
            AddUntilStep("loaded", () => scores.All(s => s.IsLoaded));
            AddAssert("only own passed scores can be pinned", () => all.Select(s => s.ContextMenuItems != null), () => Is.EqualTo(new[] { true, true, false, false }));

            AddStep("pin", () => all[0].ContextMenuItems!.Single().Action.Value());
            AddUntilStep("pinned", () => requests, () => Is.EqualTo(new[] { (1L, true) }));

            AddUntilStep("unpin from the other section", () =>
            {
                all[1].ContextMenuItems!.Single().Action.Value();
                return requests.Last() == (1L, false);
            });
        }

        private DrawableProfileScore[] all => scores.ChildrenOfType<DrawableProfileScore>().ToArray();

        private static SoloScoreInfo createScore(ulong id, int userId, bool passed = true) => new SoloScoreInfo
        {
            ID = id,
            UserID = userId,
            Passed = passed,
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
