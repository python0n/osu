// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.SignalR.Client;
using Microsoft.Extensions.DependencyInjection;
using NUnit.Framework;
using osu.Game.Online;
using osu.Game.Online.API;
using osu.Game.Online.Multiplayer;
using osu.Game.Online.Multiplayer.MatchTypes.TeamVersus;
using osu.Game.Online.Rooms;

namespace osu.Game.Tests.Online
{
    /// <summary>
    /// A room shared with stable on a running gateway: TSG_LIVE is its address, TSG_TOKEN a token of a player,
    /// TSG_MAP "id:md5". Somebody in stable has to join and play, see the script next to the gateway.
    /// </summary>
    [TestFixture]
    public class TestTsgSharedRoom
    {
        [Test]
        public async Task TestLive()
        {
            string? address = Environment.GetEnvironmentVariable("TSG_LIVE");
            if (address == null)
                Assert.Ignore("TSG_LIVE not set");

            string[] map = Environment.GetEnvironmentVariable("TSG_MAP")!.Split(':');
            var seen = new ConcurrentQueue<string>();

            var hub = new HubConnectionBuilder()
                      .WithUrl($"{address}/multiplayer", o => o.AccessTokenProvider = () => Task.FromResult(Environment.GetEnvironmentVariable("TSG_TOKEN")))
                      .AddMessagePackProtocol(o => o.SerializerOptions = SignalRUnionWorkaroundResolver.OPTIONS)
                      .Build();

            void note(string text)
            {
                seen.Enqueue(text);
                TestContext.Progress.WriteLine(text);
            }

            var loading = new TaskCompletionSource();
            var started = new TaskCompletionSource();
            var results = new TaskCompletionSource();

            hub.On<MultiplayerRoomUser>(nameof(IMultiplayerClient.UserJoined), u => note($"joined {u.UserID} {u.State} {u.MatchState}"));
            hub.On<MultiplayerRoomUser>(nameof(IMultiplayerClient.UserLeft), u => note($"left {u.UserID}"));
            hub.On<int>(nameof(IMultiplayerClient.HostChanged), u => note($"host {u}"));
            hub.On<MultiplayerRoomSettings>(nameof(IMultiplayerClient.SettingsChanged), s => note($"settings {s}"));
            hub.On<int, MultiplayerUserState>(nameof(IMultiplayerClient.UserStateChanged), (u, s) => note($"state {u} {s}"));
            hub.On<MultiplayerRoomState>(nameof(IMultiplayerClient.RoomStateChanged), s => note($"room {s}"));
            hub.On<int, MatchUserState>(nameof(IMultiplayerClient.MatchUserStateChanged), (u, s) => note($"team {u} {(s as TeamVersusUserState)?.TeamID}"));
            hub.On<MatchRoomState>(nameof(IMultiplayerClient.MatchRoomStateChanged), s => note($"slots {string.Join(',', (s as StandardMatchRoomState)?.Slots ?? Array.Empty<int?>())}"));
            hub.On<int, BeatmapAvailability>(nameof(IMultiplayerClient.UserBeatmapAvailabilityChanged), (u, a) => note($"map {u} {a.State}"));
            hub.On<int, IEnumerable<APIMod>>(nameof(IMultiplayerClient.UserModsChanged), (u, m) => note($"mods {u} {string.Join(',', m)}"));
            hub.On<MultiplayerPlaylistItem>(nameof(IMultiplayerClient.PlaylistItemAdded), i => note($"added {i.BeatmapID}"));
            hub.On<MultiplayerPlaylistItem>(nameof(IMultiplayerClient.PlaylistItemChanged), i => note($"changed {i.BeatmapID} expired {i.Expired} {i.PlayedAt}"));
            hub.On(nameof(IMultiplayerClient.LoadRequested), () => loading.TrySetResult());
            hub.On(nameof(IMultiplayerClient.GameplayStarted), () => started.TrySetResult());
            hub.On(nameof(IMultiplayerClient.ResultsReady), () => results.TrySetResult());

            await hub.StartAsync();

            var item = new MultiplayerPlaylistItem
            {
                BeatmapID = int.Parse(map[0]),
                BeatmapChecksum = map[1],
                AllowedMods = new[] { new APIMod { Acronym = "HD" } },
            };
            var room = await hub.InvokeAsync<MultiplayerRoom>(nameof(IMultiplayerLoungeServer.CreateRoom), new MultiplayerRoom(0)
            {
                Settings = new MultiplayerRoomSettings { Name = "Na zywo", Shared = true, MaxParticipants = 4 },
                Playlist = { item },
            });

            note($"created {room.RoomID} {room.Settings} users {room.Users.Count} slots {(room.MatchState as StandardMatchRoomState)?.Slots?.Length}");
            Assert.That(room.Settings.Shared, Is.True);
            Assert.That(room.CurrentPlaylistItem.AllowedMods, Has.Some.Matches<APIMod>(m => m.Acronym == "CL"));

            await hub.InvokeAsync(nameof(IMultiplayerRoomServer.ChangeBeatmapAvailability), BeatmapAvailability.LocallyAvailable());

            // the player from stable joins and is ready after a while
            await waitFor(() => seen.Contains("state 4 Ready"));
            await hub.InvokeAsync(nameof(IMultiplayerRoomServer.ChangeState), MultiplayerUserState.Ready);
            await hub.InvokeAsync(nameof(IMultiplayerRoomServer.StartMatch));
            await loading.Task.WaitAsync(TimeSpan.FromSeconds(10));
            await hub.InvokeAsync(nameof(IMultiplayerRoomServer.ChangeState), MultiplayerUserState.Loaded);
            await hub.InvokeAsync(nameof(IMultiplayerRoomServer.ChangeState), MultiplayerUserState.ReadyForGameplay);
            await started.Task.WaitAsync(TimeSpan.FromSeconds(10));
            await hub.InvokeAsync(nameof(IMultiplayerRoomServer.ChangeState), MultiplayerUserState.FinishedPlay);
            await results.Task.WaitAsync(TimeSpan.FromSeconds(10));
            await hub.InvokeAsync(nameof(IMultiplayerRoomServer.LeaveRoom));
            await hub.DisposeAsync();
        }

        private static async Task waitFor(Func<bool> condition)
        {
            for (int i = 0; i < 200 && !condition(); i++)
                await Task.Delay(100);

            Assert.That(condition());
        }
    }
}
