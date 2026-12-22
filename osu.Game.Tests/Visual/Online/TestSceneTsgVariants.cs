// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using osu.Framework.Allocation;
using osu.Framework.Extensions;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Containers;
using osu.Framework.Platform;
using osu.Framework.Screens;
using osu.Framework.Testing;
using osu.Game.Beatmaps;
using osu.Game.Online;
using osu.Game.Online.API;
using osu.Game.Online.API.Requests;
using osu.Game.Online.API.Requests.Responses;
using osu.Game.Online.Leaderboards;
using osu.Game.Overlays;
using osu.Game.Rulesets;
using osu.Game.Rulesets.Catch;
using osu.Game.Rulesets.Catch.Mods;
using osu.Game.Rulesets.Mania;
using osu.Game.Rulesets.Mods;
using osu.Game.Rulesets.Osu;
using osu.Game.Rulesets.Osu.Mods;
using osu.Game.Scoring;
using osu.Game.Screens.Play;
using osu.Game.Screens.Play.Leaderboards;
using osu.Game.Screens.Ranking;
using osu.Game.Screens.Select;
using osu.Game.Tests.Resources;
using osu.Game.Tests.Gameplay;
using osu.Game.Users;

namespace osu.Game.Tests.Visual.Online
{
    /// <summary>
    /// TSG: relax and autopilot switch the leaderboard of a map and the statistics of the player, and are ranked by pp.
    /// </summary>
    public partial class TestSceneTsgVariants : ScreenTestScene
    {
        private ScoreManager scoreManager = null!;
        private RulesetStore rulesetStore = null!;
        private BeatmapManager beatmapManager = null!;

        [Cached]
        private readonly LeaderboardManager leaderboardManager = new LeaderboardManager();

        [Cached]
        private readonly OverlayColourProvider colourProvider = new OverlayColourProvider(OverlayColourScheme.Aquamarine);

        private BeatmapInfo map = null!;
        private readonly List<string[]> requests = new List<string[]>();

        protected override IReadOnlyDependencyContainer CreateChildDependencies(IReadOnlyDependencyContainer parent)
        {
            var dependencies = new DependencyContainer(base.CreateChildDependencies(parent));

            dependencies.Cache(rulesetStore = new RealmRulesetStore(Realm));
            dependencies.Cache(beatmapManager = new BeatmapManager(LocalStorage, Realm, null, dependencies.Get<osu.Framework.Audio.AudioManager>(), Resources, dependencies.Get<GameHost>(), Beatmap.Default));
            dependencies.Cache(scoreManager = new ScoreManager(rulesetStore, () => beatmapManager, LocalStorage, Realm, API));
            Dependencies.Cache(Realm);

            return dependencies;
        }

        [BackgroundDependencyLoader]
        private void load() => LoadComponent(leaderboardManager);

        public override void SetUpSteps()
        {
            base.SetUpSteps();

            AddStep("set up", () =>
            {
                Realm.Write(r => r.RemoveAll<ScoreInfo>());

                beatmapManager.Import(TestResources.GetQuickTestBeatmapForImport()).WaitSafely();
                Realm.Write(r =>
                {
                    foreach (var b in r.All<BeatmapInfo>())
                        b.Status = BeatmapOnlineStatus.Ranked;
                });
                map = beatmapManager.GetAllUsableBeatmapSets().First().Beatmaps.First(b => b.Ruleset.OnlineID == 0);
                SelectedMods.Value = Array.Empty<Mod>();
                requests.Clear();

                ((DummyAPIAccess)API).HandleRequest = req =>
                {
                    if (req is not GetScoresRequest get)
                        return false;

                    string[] acronyms = get.Mods.Select(m => m.Acronym).ToArray();
                    requests.Add(get.Variant >= TsgVariant.Cheat ? acronyms.Append(get.Variant.ToString()).ToArray() : acronyms);

                    // the best pp has the lowest total score, as it is with relax in stable
                    var scores = Enumerable.Range(0, 5).Select(i =>
                    {
                        var score = TestResources.CreateTestScoreInfo(map);
                        score.Mods = acronyms.Contains("RX") ? new Mod[] { new OsuModRelax() } : Array.Empty<Mod>();
                        score.TotalScore = 1000 + 1000 * i;
                        score.PP = 500 - 100 * i;
                        var solo = SoloScoreInfo.ForSubmission(score);
                        solo.ID = (ulong)(100 + i);
                        return solo;
                    }).ToList();

                    get.TriggerSuccess(new APIScoresCollection { Scores = scores, ScoresCount = 5 });
                    return true;
                };
            });
        }

        [Test]
        public void TestVariantOfMods()
        {
            var osu = new OsuRuleset().RulesetInfo;

            Assert.That(new Mod[] { new OsuModHidden() }.GetTsgVariant(osu), Is.EqualTo(TsgVariant.Normal));
            Assert.That(new Mod[] { new OsuModHidden(), new OsuModRelax() }.GetTsgVariant(osu), Is.EqualTo(TsgVariant.Relax));
            Assert.That(new Mod[] { new OsuModAutopilot() }.GetTsgVariant(osu), Is.EqualTo(TsgVariant.Autopilot));
            Assert.That(new Mod[] { new OsuModRelaxCheat() }.GetTsgVariant(osu), Is.EqualTo(TsgVariant.Cheat));
            Assert.That(new Mod[] { new OsuModRelax(), new OsuModAimAssist() }.GetTsgVariant(osu), Is.EqualTo(TsgVariant.CheatRelax));
            Assert.That(new Mod[] { new OsuModAimAssist(), new OsuModRelax() }.GetTsgVariant(osu), Is.EqualTo(TsgVariant.CheatRelax));
            Assert.That(new Mod[] { new CatchModRelax() }.GetTsgVariant(new CatchRuleset().RulesetInfo), Is.EqualTo(TsgVariant.Relax));
            Assert.That(new Mod[] { new OsuModRelax() }.GetTsgVariant(new ManiaRuleset().RulesetInfo), Is.EqualTo(TsgVariant.Normal));
            Assert.That(new Mod[] { new OsuModHidden(), new OsuModRelax() }.All(m => m.Ranked), Is.True);
        }

        [Test]
        public void TestLeaderboardSwitchesWithMods()
        {
            AddStep("select map", () => Beatmap.Value = beatmapManager.GetWorkingBeatmap(map));
            AddStep("show leaderboard", () =>
            {
                var wedge = new BeatmapLeaderboardWedge { RelativeSizeAxes = Axes.Both, State = { Value = Visibility.Visible } };
                ((osu.Framework.Bindables.Bindable<BeatmapLeaderboardScope>)wedge.Scope).Value = BeatmapLeaderboardScope.Global;
                Child = wedge;
            });
            AddUntilStep("normal one fetched", () => requests.Count == 1 && requests[0].Length == 0);
            AddUntilStep("best score first", () => leaderboardManager.Scores.Value?.TopScores.First().TotalScore == 5000);
            AddStep("select hidden", () => SelectedMods.Value = new Mod[] { new OsuModHidden() });
            AddWaitStep("wait", 5);
            AddAssert("nothing fetched", () => requests.Count == 1);
            AddStep("select relax", () => SelectedMods.Value = new Mod[] { new OsuModHidden(), new OsuModRelax() });
            AddUntilStep("relax fetched, without hidden", () => requests.Count == 2 && requests[1].SequenceEqual(new[] { "RX" }));
            AddUntilStep("best pp first", () => leaderboardManager.Scores.Value?.TopScores.First().PP == 500);
            AddUntilStep("pp shown", () => this.ChildrenOfType<BeatmapLeaderboardScore>().Any(s => s.ChildrenOfType<osu.Game.Graphics.Sprites.OsuSpriteText>().Any(t => t.Text == "500pp")));
            AddStep("deselect", () => SelectedMods.Value = Array.Empty<Mod>());
            AddUntilStep("normal one again", () => requests.Count == 3 && requests[2].Length == 0);
            AddStep("select a cheat", () => SelectedMods.Value = new Mod[] { new OsuModTimewarp() });
            AddUntilStep("cheat fetched", () => requests.Count == 4 && requests[3].SequenceEqual(new[] { "Cheat" }));
            AddStep("add relax", () => SelectedMods.Value = new Mod[] { new OsuModTimewarp(), new OsuModRelax() });
            AddUntilStep("cheat + relax fetched", () => requests.Count == 5 && requests[4].SequenceEqual(new[] { "RX", "CheatRelax" }));
            AddStep("remove", () => Clear());
        }

        [TestCase(true, 450, 2)]
        [TestCase(false, 450, 4)]
        public void TestResults(bool relax, double pp, int position)
        {
            ScoreInfo score = null!;

            AddStep("show results", () =>
            {
                leaderboardManager.FetchWithCriteria(new LeaderboardCriteria(map, map.Ruleset, BeatmapLeaderboardScope.Global, null));
                score = TestResources.CreateTestScoreInfo(map);
                score.Mods = relax ? new Mod[] { new OsuModRelax() } : Array.Empty<Mod>();
                score.TotalScore = 2500;
                score.PP = pp;
                score.Position = null;
                score.User = API.LocalUser.Value;
                LoadScreen(new SoloResultsScreen(score));
            });
            AddUntilStep("loaded", () => (Stack.CurrentScreen as Drawable)?.IsLoaded == true);
            AddUntilStep($"#{position}", () => this.ChildrenOfType<ScorePanelList>().SingleOrDefault()?.GetPanelForScore(score).ScorePosition.Value == position);
            AddAssert("right leaderboard", () => requests.Last().Contains("RX") == relax);
        }

        [Test]
        public void TestLiveLeaderboard()
        {
            SoloGameplayLeaderboardProvider provider = null!;
            GameplayState state = null!;
    
            AddStep("fetch relax", () => leaderboardManager.FetchWithCriteria(new LeaderboardCriteria(map, map.Ruleset, BeatmapLeaderboardScope.Global, null, Variant: TsgVariant.Relax)));
            AddUntilStep("fetched", () => leaderboardManager.Scores.Value?.TopScores.Count == 5);
            AddStep("play", () =>
            {
                state = TestGameplayState.Create(new OsuRuleset(), new Mod[] { new OsuModRelax() });
                Child = new DependencyProvidingContainer
                {
                    RelativeSizeAxes = Axes.Both,
                    CachedDependencies = new (Type, object)[] { (typeof(GameplayState), state), (typeof(osu.Game.Rulesets.Scoring.ScoreProcessor), state.ScoreProcessor) },
                    Child = provider = new SoloGameplayLeaderboardProvider(),
                };
            });
            AddUntilStep("others have pp", () => provider.Scores.Where(s => !s.Tracked).Select(s => s.TotalScore.Value).SequenceEqual(new long[] { 500, 400, 300, 200, 100 }));
            AddStep("get score", () => state.ScoreProcessor.TotalScore.Value = 400_000);
            AddAssert("own score has pp, not points", () => provider.Scores.Single(s => s.Tracked).TotalScore.Value, () => Is.LessThan(1000));
            AddStep("remove", () => Clear());
        }

        [Test]
        public void TestStatistics()
        {
            LocalUserStatisticsProvider provider = null!;
            var osu = new OsuRuleset().RulesetInfo;

            AddStep("log in", () =>
            {
                ((DummyAPIAccess)API).HandleRequest = req =>
                {
                    if (req is not GetUserRequest get)
                        return false;

                    get.TriggerSuccess(new APIUser { Id = 1001, Statistics = new UserStatistics { PP = 1000 * ((int)get.Variant + 1), GlobalRank = (int)get.Variant + 1 } });
                    return true;
                };
                ((DummyAPIAccess)API).LocalUser.Value = new APIUser { Id = 1001 };
                Child = provider = new LocalUserStatisticsProvider();
            });
            AddUntilStep("all fetched", () => provider.GetStatisticsFor(osu)?.PP == 1000 && provider.GetStatisticsFor(osu, TsgVariant.Relax)?.PP == 2000
                                                                                     && provider.GetStatisticsFor(osu, TsgVariant.Autopilot)?.PP == 3000);
            AddAssert("no relax in mania", () => provider.GetStatisticsFor(new ManiaRuleset().RulesetInfo, TsgVariant.Relax) == null);

            UserRankPanel panel = null!;
            AddStep("show panel", () =>
            {
                Ruleset.Value = osu;
                Child = new DependencyProvidingContainer
                {
                    AutoSizeAxes = Axes.Both,
                    CachedDependencies = new (Type, object)[] { (typeof(LocalUserStatisticsProvider), provider = new LocalUserStatisticsProvider()) },
                    Children = new Drawable[] { provider, panel = new UserRankPanel(new APIUser { Id = 1001, Username = "Python-" }) { Width = 300 } }
                };
            });
            AddUntilStep("normal rank", () => rank(panel) == 1);
            AddStep("select relax", () => SelectedMods.Value = new Mod[] { new OsuModRelax() });
            AddUntilStep("relax rank", () => rank(panel) == 2);
            AddStep("select autopilot", () => SelectedMods.Value = new Mod[] { new OsuModAutopilot() });
            AddUntilStep("autopilot rank", () => rank(panel) == 3);
            AddStep("remove", () => Clear());
        }

        private static int? rank(UserRankPanel panel) => panel.ChildrenOfType<osu.Game.Overlays.Profile.Header.Components.GlobalRankDisplay>().SingleOrDefault()?.UserStatistics.Value?.GlobalRank;
    }
}
