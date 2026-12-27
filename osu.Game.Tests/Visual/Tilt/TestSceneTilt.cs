// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using osu.Framework.Allocation;
using osu.Framework.Audio;
using osu.Framework.Extensions;
using osu.Framework.Platform;
using osu.Framework.Screens;
using osu.Framework.Testing;
using osu.Game.Beatmaps;
using osu.Game.Database;
using osu.Game.Graphics.Containers;
using osu.Game.Graphics.Sprites;
using osu.Game.Graphics.UserInterface;
using osu.Game.Graphics.UserInterfaceV2;
using osu.Game.Localisation;
using osu.Game.Online.API;
using osu.Game.Online.API.Requests;
using osu.Game.Online.API.Requests.Responses;
using osu.Game.Overlays;
using osu.Game.Rulesets;
using osu.Game.Rulesets.Osu.Mods;
using osu.Game.Rulesets.Scoring;
using osu.Game.Screens.Tilt;
using osu.Game.Tests.Resources;

namespace osu.Game.Tests.Visual.Tilt
{
    public partial class TestSceneTilt : ScreenTestScene
    {
        [Cached(typeof(IDialogOverlay))]
        private readonly DialogOverlay dialogs = new DialogOverlay();

        private readonly List<DuelMoveRequest> moves = new List<DuelMoveRequest>();

        private BeatmapManager beatmaps = null!;
        private TiltClient client = null!;
        private TiltDuelScreen screen = null!;
        private APIDuel? duel;
        private long revision = 1;
        private long id;
        private bool joined;
        private int downloads;
        private string program = @"free";
        private bool waiting;

        [BackgroundDependencyLoader]
        private void load(GameHost host, AudioManager audio)
        {
            Dependencies.Cache(new RealmRulesetStore(Realm));
            Dependencies.Cache(beatmaps = new BeatmapManager(LocalStorage, Realm, null, audio, Resources, host, Beatmap.Default));
            Dependencies.Cache(new BeatmapModelDownloader(beatmaps, API));
            Dependencies.Cache(client = new TiltClient());
            Dependencies.Cache(Realm);

            base.Content.Add(client);
            Add(dialogs);
        }

        [SetUpSteps]
        public override void SetUpSteps()
        {
            base.SetUpSteps();

            AddStep("set up", () =>
            {
                moves.Clear();
                duel = null;
                joined = false;
                downloads = 0;
                program = @"free";
                waiting = false;
                client.Leave();
                ((DummyAPIAccess)API).HandleRequest = answer;
            });
        }

        [TearDownSteps]
        public override void TearDownSteps()
        {
            // nobody is there to answer the question whether to leave
            AddStep("forget the duel", () =>
            {
                duel = null;
                client.Leave();
            });
            base.TearDownSteps();
        }

        private bool answer(APIRequest request)
        {
            switch (request)
            {
                case GetDuelPlayerRequest player:
                    player.TriggerSuccess(new APIDuelPlayer { Level = 5, Limits = new List<int> { 32, 40 }, Story = new APIDuel.Story { Wins = 1, Ghosts = new Dictionary<string, int> { [@"farm"] = 1, [@"newer than the game"] = 1 } } });
                    return true;

                case GetDuelRequest ask:
                    if (duel == null) ask.TriggerSuccess(new APIDuelState { Program = program, Status = waiting ? @"waiting" : @"none", Revision = revision });
                    // the server keeps the others waiting
                    else if (ask.Known < revision) ask.TriggerSuccess(state());
                    return true;

                case JoinDuelRequest join:
                    joined = true;
                    duel = started();
                    join.TriggerSuccess(state());
                    return true;

                case DuelMoveRequest move:
                    moves.Add(move);
                    move.TriggerSuccess(state());
                    return true;

                case DownloadBeatmapSetRequest download:
                    downloads++;
                    download.TriggerFailure(new System.OperationCanceledException());
                    return true;

                case LeaveDuelRequest leave:
                    leave.TriggerSuccess();
                    return true;
            }

            return false;
        }

        private APIDuelState state() => new APIDuelState { Status = @"duel", Program = @"busy", Revision = revision, Duel = duel };

        private APIDuel started() => new APIDuel
        {
            ID = ++id,
            Round = 1,
            Phase = @"offer",
            Seconds = 30,
            Players = new List<APIDuel.Player>
            {
                new APIDuel.Player { ID = 3, Name = @"me", Limit = 40, Tokens = 2 },
                new APIDuel.Player { ID = 4, Name = @"tsgsama", Limit = 32, Tokens = 2, IsProgram = true },
            },
            Table = Enumerable.Range(1, 3).Select(i => new APIDuel.Slot { State = @"open", Power = i }).ToList(),
        };

        private void change(System.Action<APIDuel> what) => AddStep("the server changes something", () =>
        {
            what(duel!);
            revision++;
            client.Refresh();
        });

        private void sit()
        {
            AddStep("sit down", () =>
            {
                duel = started();
                revision++;
                client.Refresh();
                LoadScreen(screen = new TiltDuelScreen(duel));
            });
            AddUntilStep("at the table", () => screen.IsCurrentScreen() && screen.IsLoaded);
        }

        /// <summary>For texts which are split into words to fit in a few lines.</summary>
        private bool told(string text) => Stack.ChildrenOfType<OsuTextFlowContainer>().Any(f => string.Concat(f.ChildrenOfType<OsuSpriteText>().Select(s => s.Text.ToString())).Replace(@" ", string.Empty) == text.Replace(@" ", string.Empty));

        private bool shown(string text) => Stack.ChildrenOfType<OsuSpriteText>().Any(t => t.IsPresent && t.Text.ToString() == TsgText.Of(text).ToString());

        [Test]
        public void TestLobbyLeadsToTable()
        {
            TiltScreen lobby = null!;
            AddStep("open", () => LoadScreen(lobby = new TiltScreen()));
            AddUntilStep("free", () => lobby.ChildrenOfType<RoundedButton>().Count(b => b.Enabled.Value), () => Is.EqualTo(2));
            AddAssert("known ghost only", () => lobby.ChildrenOfType<TiltGhost>().Count(), () => Is.EqualTo(TiltInfo.GHOSTS.Length + 1));
            AddStep("play with tsgsama", () => lobby.ChildrenOfType<RoundedButton>().ElementAt(1).TriggerClick());
            AddUntilStep("table opened", () => joined && Stack.CurrentScreen is TiltDuelScreen);
        }

        [Test]
        public void TestProgramIsBusy()
        {
            AddStep("she plays with somebody", () => program = @"busy");
            AddStep("open", () => LoadScreen(new TiltScreen()));
            AddUntilStep("says what to do", () => told(@"tsgsama is playing with somebody else. Look for an opponent and she will come when she is done."));
            AddStep("look for somebody", () =>
            {
                waiting = true;
                revision++;
                client.Refresh();
            });
            AddUntilStep("says that she will come", () => told(@"Looking for somebody. When nobody comes, tsgsama will after her duel. Stay on this screen."));
        }

        [Test]
        public void TestChoosing()
        {
            sit();
            AddStep("take the maps", () => screen.ChildrenOfType<RoundedButton>().First().TriggerClick());
            AddAssert("sent", () => moves.Single().Action, () => Is.EqualTo(@"lock_in"));

            change(d =>
            {
                d.Phase = @"pick";
                d.OnTable = new List<int> { 1, 2, 3 };
                d.Table = Enumerable.Range(1, 3).Select(_ => new APIDuel.Slot { State = @"covered" }).ToList();
                d.Players[0].Cards = new List<APIDuel.Card>
                {
                    new APIDuel.Card { Name = @"breathe", Level = 1, Playable = false },
                    new APIDuel.Card { Name = @"peek", Level = 1, Playable = true, NeedsMap = true },
                };
            });
            AddUntilStep("maps can be chosen", () => screen.ChildrenOfType<TiltMapCard>().Count(m => m.Selectable), () => Is.EqualTo(3));
            AddStep("card which does not work", () => screen.ChildrenOfType<TiltHandCard>().First().TriggerClick());
            AddAssert("nothing sent", () => moves.Count, () => Is.EqualTo(1));
            AddStep("point a card at a map", () =>
            {
                screen.ChildrenOfType<TiltHandCard>().Last().TriggerClick();
                screen.ChildrenOfType<TiltMapCard>().ElementAt(2).TriggerClick();
            });
            AddAssert("card sent", () => (moves.Last().Action, moves.Last().Index, moves.Last().MapIndex), () => Is.EqualTo((@"card", 1, (int?)2)));
        }

        [Test]
        public void TestPlaying()
        {
            BeatmapInfo map = null!;

            AddStep("import a map", () => map = beatmaps.Import(new ImportTask(TestResources.GetTestBeatmapForImport())).GetResultSafely()!.Value.Beatmaps.First(b => b.Ruleset.OnlineID == 0).Detach());
            sit();
            change(d =>
            {
                d.Phase = @"play";
                d.Table[0].State = @"revealed";
                d.NowPlaying = new APIDuel.Playing
                {
                    Power = 1,
                    Added = 1,
                    Mods = new List<string> { @"HD" },
                    Beatmap = new APITrainingPlan.Map { ID = map.OnlineID, SetID = map.BeatmapSet!.OnlineID, Artist = @"a", Title = @"t" },
                };
            });
            AddUntilStep("said that the map is here", () => moves.LastOrDefault()?.Action, () => Is.EqualTo(@"ready"));
            AddWaitStep("wait", 5);
            AddAssert("not without the opponent", () => screen.IsCurrentScreen());
            change(d => d.NowPlaying!.Go = true);
            AddUntilStep("play started", () => Stack.CurrentScreen is TiltPlayer { IsLoaded: true });
            AddAssert("with Hidden", () => ((TiltPlayer)Stack.CurrentScreen).Mods.Value.Single() is OsuModHidden);
            AddStep("run out of health", () => ((TiltPlayer)Stack.CurrentScreen).ChildrenOfType<HealthProcessor>().Single().Health.Value = 0);
            AddWaitStep("wait", 5);
            AddAssert("still playing", () => Stack.CurrentScreen is TiltPlayer player && !player.GameplayState.HasFailed);
            AddStep("leave without a hit", () => Stack.CurrentScreen.Exit());
            AddUntilStep("back at the table", () => screen.IsCurrentScreen());
            AddUntilStep("asked what now", () => shown(@"Give this map up"));
            AddStep("give up", () => screen.ChildrenOfType<RoundedButton>().Last().TriggerClick());
            AddAssert("sent", () => moves.Last().Action, () => Is.EqualTo(@"give_up"));

            // done before the opponent
            change(d =>
            {
                d.Turn = 1;
                d.Players[1].IsProgram = false;
                d.NowPlaying = new APIDuel.Playing
                {
                    Slot = 1,
                    Seat = 1,
                    Go = true,
                    Beatmap = new APITrainingPlan.Map { ID = map.OnlineID, SetID = map.BeatmapSet!.OnlineID, Artist = @"a", Title = @"t", Length = 95 },
                };
            });
            AddUntilStep("can watch, but does not have to", () => screen.ChildrenOfType<RoundedButton>().Count(b => b.IsPresent), () => Is.EqualTo(1));
            AddAssert("nothing on the stage", () => !screen.ChildrenOfType<TiltMapInfo>().Any());
            AddStep("watch", () => screen.ChildrenOfType<RoundedButton>().Single().TriggerClick());
            AddUntilStep("waits for the first moments", () => screen.ChildrenOfType<TiltMapInfo>().Count(), () => Is.EqualTo(1));
            change(d =>
            {
                d.Phase = @"offer";
                d.Round = 2;
                d.Turn = 0;
                d.NowPlaying = null;
            });
            AddUntilStep("next round", () => !screen.ChildrenOfType<TiltMapInfo>().Any() && screen.ChildrenOfType<RoundedButton>().Any());
        }

        [Test]
        public void TestMapWithoutItsNumber()
        {
            BeatmapInfo map = null!;

            AddStep("import a map", () => map = import());
            AddStep("forget the number", () => Realm.Write(r => r.Find<BeatmapInfo>(map.ID)!.ResetOnlineInfo()));
            sit();
            playMap(() => map, () => map.MD5Hash);
            AddUntilStep("play started", () => Stack.CurrentScreen is TiltPlayer { IsLoaded: true });
            AddAssert("score can be sent", () => ((TiltPlayer)Stack.CurrentScreen).Beatmap.Value.BeatmapInfo.OnlineID, () => Is.EqualTo(map.OnlineID));
            AddStep("leave", () => Stack.CurrentScreen.Exit());
        }

        [Test]
        public void TestMapInAnotherVersion()
        {
            BeatmapInfo map = null!;

            AddStep("import a map", () => map = import());
            sit();
            playMap(() => map, () => @"00000000000000000000000000000000");
            AddUntilStep("tried to download", () => downloads, () => Is.EqualTo(1));
            AddUntilStep("asked what now", () => shown(@"Give this map up"));
            change(_ => { });
            AddWaitStep("wait", 5);
            AddAssert("still asked", () => shown(@"Give this map up") && shown(@"Play it again"));
            AddStep("again", () => screen.ChildrenOfType<RoundedButton>().First().TriggerClick());
            AddUntilStep("tried once more", () => downloads, () => Is.EqualTo(2));
            AddStep("right version comes", () => duel!.NowPlaying!.Beatmap.Checksum = map.MD5Hash);
            AddUntilStep("play started", () => Stack.CurrentScreen is TiltPlayer { IsLoaded: true });
            AddStep("leave", () => Stack.CurrentScreen.Exit());
        }

        private BeatmapInfo import() =>
            beatmaps.Import(new ImportTask(TestResources.GetTestBeatmapForImport())).GetResultSafely()!.Value.Beatmaps.First(b => b.Ruleset.OnlineID == 0).Detach();

        private void playMap(System.Func<BeatmapInfo> map, System.Func<string> checksum) => change(d =>
        {
            d.Phase = @"play";
            d.Table[0].State = @"revealed";
            d.NowPlaying = new APIDuel.Playing
            {
                Power = 1,
                Added = 1,
                Go = true,
                Beatmap = new APITrainingPlan.Map { ID = map().OnlineID, SetID = map().BeatmapSet!.OnlineID, Checksum = checksum(), Artist = @"a", Title = @"t" },
            };
        });

        [Test]
        public void TestWhatEverybodyTook()
        {
            sit();
            AddStep("cover", () =>
            {
                duel!.Phase = @"pick";
                duel.Table = Enumerable.Range(1, 3).Select(_ => new APIDuel.Slot { State = @"covered" }).ToList();
            });
            change(d => d.Turn = 1);
            AddWaitStep("wait", 5);
            change(d =>
            {
                d.Phase = @"play";
                d.Turn = 0;
                d.Table[0] = new APIDuel.Slot { State = @"revealed", Power = 2 };
                d.Table[2] = new APIDuel.Slot { State = @"revealed", Power = 7 };
                d.NowPlaying = new APIDuel.Playing { Power = 2, Added = 2, Beatmap = new APITrainingPlan.Map { ID = 75, SetID = 1, Artist = @"a", Title = @"t" } };
                d.Log = new List<APIDuel.Event>
                {
                    new APIDuel.Event { Name = @"took", Seat = 0, Slot = 0 },
                    new APIDuel.Event { Name = @"took", Seat = 1, Slot = 2 },
                    new APIDuel.Event
                    {
                        Name = @"reveal",
                        Plays = new List<APIDuel.Taken>
                        {
                            new APIDuel.Taken { Seat = 0, Slot = 0, Power = 2, Beatmap = new APITrainingPlan.Map { ID = 75, SetID = 1, Title = @"DISCO PRINCE", DifficultyName = @"Normal", Stars = 2.41, Length = 142 } },
                            new APIDuel.Taken { Seat = 1, Slot = 2, Power = 7, Beatmap = new APITrainingPlan.Map { ID = 76, SetID = 2, Title = @"A much longer title than any other one here", DifficultyName = @"Extra", Stars = 6.4, Length = 95 } },
                        }
                    },
                };
                d.LogCount = 3;
            });
            AddUntilStep("she takes hers", () => told(@"tsgsama takes this one"));
            AddUntilStep("both are shown", () => screen.ChildrenOfType<TiltReveal>().Any());
            AddAssert("not playing yet", () => !screen.ChildrenOfType<TiltMapInfo>().Any());
            AddUntilStep("what she took", () => shown(@"DISCO PRINCE") && shown(TsgText.Of(@"{0} took", @"tsgsama").ToString()) && screen.ChildrenOfType<TiltReveal>().Single().ChildrenOfType<OsuSpriteText>().Any(t => t.Text.ToString() == @"7"));
            AddUntilStep("then the map", () => screen.ChildrenOfType<TiltMapInfo>().Any() && !screen.ChildrenOfType<TiltReveal>().Any());
        }

        [Test]
        public void TestResultsOfBoth()
        {
            sit();
            change(d =>
            {
                d.Round = 2;
                d.Log = new List<APIDuel.Event>
                {
                    new APIDuel.Event
                    {
                        Name = @"results",
                        Plays = new List<APIDuel.Taken>
                        {
                            new APIDuel.Taken { Seat = 0, Power = 2, Gained = 1, Accuracy = 0.9912, MaxCombo = 314, Beatmap = new APITrainingPlan.Map { Title = @"DISCO PRINCE", DifficultyName = @"Normal", Stars = 2.41 } },
                            new APIDuel.Taken { Seat = 1, Power = 7, Gained = 12, Misses = 23, Accuracy = 0.874, MaxCombo = 120, Mods = new List<string> { @"HD" }, Beatmap = new APITrainingPlan.Map { Title = @"Another one", DifficultyName = @"Extra", Stars = 6.4 } },
                        }
                    },
                    new APIDuel.Event { Name = @"played", Seat = 0, Power = 2, Gained = 1, Passed = true },
                };
                d.LogCount = 2;
            });
            AddUntilStep("both results", () => shown(@"99.12%") && shown(@"87.40%"));
            AddUntilStep("closed", () => !screen.ChildrenOfType<TiltResults>().Any() && screen.ChildrenOfType<RoundedButton>().Any());
            AddUntilStep("next round", () => shown(@"round 2"));
            AddWaitStep("wait", 2);
            AddStep("again", () => screen.ChildrenOfType<IconButton>().First().TriggerClick());
            AddUntilStep("both results", () => shown(@"87.40%"));
            AddStep("enough", () => screen.ChildrenOfType<IconButton>().First().TriggerClick());
            AddUntilStep("closed", () => !screen.ChildrenOfType<TiltResults>().Any());
        }

        [Test]
        public void TestLeavingAsksFirst()
        {
            sit();
            AddStep("exit", () => screen.Exit());
            AddUntilStep("asked", () => dialogs.CurrentDialog != null);
            AddAssert("still there", () => screen.IsCurrentScreen());
            AddStep("confirm", () => dialogs.CurrentDialog!.PerformOkAction());
            AddUntilStep("left", () => !screen.IsCurrentScreen());
            AddAssert("sent", () => moves.Last().Action, () => Is.EqualTo(@"leave"));
        }

        [Test]
        public void TestTheEnd()
        {
            sit();
            change(d =>
            {
                d.Log = new List<APIDuel.Event>
                {
                    new APIDuel.Event { Name = @"rule", Seat = 1, Rule = @"decree" },
                    new APIDuel.Event { Name = @"card", Seat = 1, Card = @"smash", Slot = 1, Level = 1 },
                    new APIDuel.Event { Name = @"something from a newer server" },
                    new APIDuel.Event { Name = @"played", Seat = 1, Power = 7, Gained = 17, Hit = 1, Misses = 40, Missed = 0.4 },
                    new APIDuel.Event { Name = @"over", Seat = 0 },
                };
                d.LogCount = 5;
                d.Phase = @"over";
                d.Winner = 0;
                d.Reason = @"tilt";
                d.Players[1].Tilt = 35;
                d.Progress = new APIDuel.Story { Offered = new List<string> { @"farm", @"sleep" } };
            });
            AddUntilStep("won", () => shown(@"You won!"));
            AddAssert("two ghosts to take", () => screen.ChildrenOfType<TiltEnding>().Single().ChildrenOfType<TiltGhost>().Count(), () => Is.EqualTo(2));
            AddStep("exit", () => screen.Exit());
            AddUntilStep("left without a question", () => !screen.IsCurrentScreen());
        }
    }
}
