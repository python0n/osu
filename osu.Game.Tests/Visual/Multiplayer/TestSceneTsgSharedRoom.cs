// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System.Linq;
using NUnit.Framework;
using osu.Framework.Bindables;
using osu.Framework.Testing;
using osu.Game.Graphics.UserInterface;
using osu.Game.Graphics.UserInterfaceV2;
using osu.Game.Online.API;
using osu.Game.Online.Multiplayer;
using osu.Game.Online.Rooms;
using osu.Game.Rulesets.Mods;
using osu.Game.Rulesets.Osu;
using osu.Game.Rulesets.Osu.Mods;
using osu.Game.Screens.OnlinePlay.Multiplayer;
using osu.Game.Screens.OnlinePlay.Multiplayer.Match;
using osu.Game.Tests.Beatmaps;

namespace osu.Game.Tests.Visual.Multiplayer
{
    /// <summary>
    /// A new room is shared with stable as long as stable has everything that was chosen.
    /// </summary>
    public partial class TestSceneTsgSharedRoom : MultiplayerTestScene
    {
        private Room room = null!;

        private Bindable<MultiplayerMatchSettingsOverlay.RoomPlayers> players => this.ChildrenOfType<FormEnumDropdown<MultiplayerMatchSettingsOverlay.RoomPlayers>>().Single().Current;
        private Bindable<QueueMode> queueMode => this.ChildrenOfType<OsuEnumDropdown<QueueMode>>().Single().Current;
        private Bindable<bool> autoSkip => this.ChildrenOfType<MultiplayerMatchSettingsOverlay>().Single().ChildrenOfType<OsuCheckbox>().Single().Current;

        public override void SetUpSteps()
        {
            base.SetUpSteps();

            AddStep("load match", () => LoadScreen(new MultiplayerMatchSubScreen(room = new Room { Name = "Test Room", Shared = true })));
            AddUntilStep("wait for load", () => this.ChildrenOfType<MultiplayerMatchSettingsOverlay.CreateOrUpdateButton>().SingleOrDefault()?.IsLoaded == true);
            assertShared(true);
        }

        public override void TearDownSteps()
        {
            // otherwise leaving asks about a room which was not created
            AddStep("forget the map", () => room.Playlist = []);
            base.TearDownSteps();
        }

        [Test]
        public void TestSettings()
        {
            AddStep("all players pick maps", () => queueMode.Value = QueueMode.AllPlayers);
            assertShared(false);
            AddStep("auto skip too", () => autoSkip.Value = true);
            AddStep("only host picks maps", () => queueMode.Value = QueueMode.HostOnly);
            assertShared(false);
            AddStep("no auto skip", () => autoSkip.Value = false);
            assertShared(true);
        }

        [Test]
        public void TestMods()
        {
            choose("nothing");
            assertShared(true);
            choose("HD HR", new OsuModHidden(), new OsuModHardRock());
            assertShared(true);
            choose("WU", new ModWindUp());
            assertShared(false);
            choose("DT", new OsuModDoubleTime());
            assertShared(true);
            choose("own speed", new OsuModDoubleTime { SpeedChange = { Value = 1.3 } });
            assertShared(false);
            choose("nothing");
            assertShared(true);

            AddStep("all free mods", () => room.Playlist = [item(free: new OsuRuleset().CreateAllMods().Where(m => m.UserPlayable).ToArray())]);
            assertShared(true);
            AddStep("only free mods of lazer", () => room.Playlist = [item(free: [new ModWindUp(), new OsuModWiggle()])]);
            assertShared(false);
            AddStep("HD with free mods", () => room.Playlist = [item([new OsuModHidden()], [new OsuModHardRock()])]);
            assertShared(false);
            AddStep("freestyle", () => room.Playlist = [new PlaylistItem(new TestBeatmap(new OsuRuleset().RulesetInfo).BeatmapInfo) { Freestyle = true }]);
            assertShared(false);
        }

        [Test]
        public void TestOwnChoiceIsKept()
        {
            AddStep("turn off", () => players.Value = MultiplayerMatchSettingsOverlay.RoomPlayers.OnlyLazer);
            choose("WU", new ModWindUp());
            assertShared(false);
            choose("nothing");
            AddAssert("can be turned on", () => !players.Disabled);
            AddAssert("still off", () => players.Value == MultiplayerMatchSettingsOverlay.RoomPlayers.OnlyLazer);
        }

        [Test]
        public void TestCreate()
        {
            choose("nothing");
            ClickButtonWhenEnabled<MultiplayerMatchSettingsOverlay.CreateOrUpdateButton>();
            AddUntilStep("joined", () => RoomJoined);
            AddAssert("shared", () => MultiplayerClient.ServerRoom!.Settings.Shared);
        }

        [Test]
        public void TestCreateOnlyLazer()
        {
            choose("WU", new ModWindUp());
            ClickButtonWhenEnabled<MultiplayerMatchSettingsOverlay.CreateOrUpdateButton>();
            AddUntilStep("joined", () => RoomJoined);
            AddAssert("not shared", () => !MultiplayerClient.ServerRoom!.Settings.Shared);
        }

        private void choose(string name, params Mod[] mods) => AddStep($"choose {name}", () => room.Playlist = [item(mods)]);

        private void assertShared(bool expected)
        {
            AddAssert($"shared: {expected}", () => players.Value == MultiplayerMatchSettingsOverlay.RoomPlayers.Everybody, () => Is.EqualTo(expected));
            AddAssert($"greyed out: {!expected}", () => players.Disabled, () => Is.EqualTo(!expected));
        }

        private static PlaylistItem item(Mod[]? required = null, Mod[]? free = null) => new PlaylistItem(new TestBeatmap(new OsuRuleset().RulesetInfo).BeatmapInfo)
        {
            RulesetID = 0,
            RequiredMods = (required ?? []).Select(m => new APIMod(m)).ToArray(),
            AllowedMods = (free ?? []).Select(m => new APIMod(m)).ToArray(),
        };
    }
}
