// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using osu.Framework.Allocation;
using osu.Framework.Extensions;
using osu.Framework.Extensions.LocalisationExtensions;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Cursor;
using osu.Framework.Graphics.UserInterface;
using osu.Framework.Testing;
using osu.Game.Beatmaps;
using osu.Game.Graphics.Carousel;
using osu.Game.Graphics.Cursor;
using osu.Game.Graphics.UserInterface;
using osu.Game.Online.API;
using osu.Game.Online.API.Requests;
using osu.Game.Overlays;
using osu.Game.Screens.Select;
using osu.Game.Tests.Resources;
using osuTK.Input;

namespace osu.Game.Tests.Visual.SongSelect
{
    /// <summary>
    /// TSG: nominators change statuses of maps from the menu under the right mouse button.
    /// </summary>
    public partial class TestSceneMapStatusMenu : OsuManualInputManagerTestScene
    {
        [Cached]
        private OverlayColourProvider colours = new OverlayColourProvider(OverlayColourScheme.Aquamarine);

        private DummyAPIAccess dummyAPI => (DummyAPIAccess)API;

        private readonly List<SetMapStatusRequest> requests = new List<SetMapStatusRequest>();

        private BeatmapSetInfo beatmapSet = null!;
        private PanelBeatmapSet panel = null!;

        [Test]
        public void TestNominatorChangesWholeMap()
        {
            createPanel(nominator: true, online: true);
            AddStep("right click", () =>
            {
                InputManager.MoveMouseTo(panel);
                InputManager.Click(MouseButton.Right);
            });
            AddUntilStep("item shown", () => this.ChildrenOfType<DrawableOsuMenuItem>().Any(i => i.Item is MapStatusMenuItem));
            AddStep("hover it", () => InputManager.MoveMouseTo(this.ChildrenOfType<DrawableOsuMenuItem>().Single(i => i.Item is MapStatusMenuItem)));
            AddUntilStep("statuses shown", () => this.ChildrenOfType<DrawableOsuMenuItem>().Any(i => i.IsPresent && isStatus(i, BeatmapOnlineStatus.Loved)));
            AddStep("choose loved", () =>
            {
                InputManager.MoveMouseTo(this.ChildrenOfType<DrawableOsuMenuItem>().First(i => i.IsPresent && isStatus(i, BeatmapOnlineStatus.Loved)));
                InputManager.Click(MouseButton.Left);
            });
            AddUntilStep("request sent", () => requests, () => Has.Count.EqualTo(1));
            AddAssert("for the whole map", () => requests[0].BeatmapSetID == beatmapSet.OnlineID && requests[0].BeatmapID == null);
            AddAssert("with the status", () => requests[0].Status, () => Is.EqualTo(BeatmapOnlineStatus.Loved));
        }

        [Test]
        public void TestNobodyElseSeesIt()
        {
            createPanel(nominator: false, online: true);
            AddAssert("no item", () => panel.ContextMenuItems.OfType<MapStatusMenuItem>(), () => Is.Empty);
        }

        [Test]
        public void TestNotForMapsUnknownToServer()
        {
            createPanel(nominator: true, online: false);
            AddAssert("no item", () => panel.ContextMenuItems.OfType<MapStatusMenuItem>(), () => Is.Empty);
        }

        [Test]
        public void TestDifficulty()
        {
            createPanel(nominator: true, online: true);
            AddStep("choose ranked for one difficulty", () =>
                MapStatusMenuItem.ForDifficulty(beatmapSet.Beatmaps[0], API, Realm, null).Single().Items[0].Action.Value?.Invoke());
            AddUntilStep("request sent", () => requests, () => Has.Count.EqualTo(1));
            AddAssert("for the difficulty", () => requests[0].BeatmapID, () => Is.EqualTo(beatmapSet.Beatmaps[0].OnlineID));
            AddAssert("ranked", () => requests[0].Status, () => Is.EqualTo(BeatmapOnlineStatus.Ranked));
        }

        private static bool isStatus(DrawableOsuMenuItem item, BeatmapOnlineStatus status)
            => item.Item.Text.Value.ToString() == status.GetLocalisableDescription().ToString();

        private void createPanel(bool nominator, bool online) => AddStep("create panel", () =>
        {
            requests.Clear();
            dummyAPI.LocalUser.Value.IsNominator = nominator;
            dummyAPI.HandleRequest = request =>
            {
                if (request is not SetMapStatusRequest status)
                    return false;

                requests.Add(status);
                status.TriggerSuccess(new SetMapStatusRequest.Response { OnlineID = status.BeatmapSetID });
                return true;
            };

            beatmapSet = TestResources.CreateTestBeatmapSetInfo(3);
            if (!online)
                beatmapSet.OnlineID = -1;

            Child = new OsuContextMenuContainer
            {
                RelativeSizeAxes = Axes.Both,
                Child = panel = new PanelBeatmapSet
                {
                    Anchor = Anchor.Centre,
                    Origin = Anchor.Centre,
                    RelativeSizeAxes = Axes.X,
                    Width = 0.5f,
                    Item = new CarouselItem(new GroupedBeatmapSet(null, beatmapSet)),
                },
            };
        });
    }
}
