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
using osu.Game.Graphics.Sprites;
using osu.Game.Graphics.UserInterface;
using osu.Game.Localisation;
using osu.Game.Online.API;
using osu.Game.Online.API.Requests;
using osu.Game.Online.API.Requests.Responses;
using osu.Game.Overlays;
using osu.Game.Overlays.Profile.Sections.Ranks;
using osu.Game.Overlays.Rankings;
using osu.Game.Overlays.Rankings.Tables;
using osu.Game.Scoring;
using osu.Game.Screens.Tilt;
using osu.Game.Users;

namespace osu.Game.Tests.Visual.Online
{
    /// <summary>
    /// Rankings of TSG!cheat and TSG!tilt can be looked at season by season.
    /// </summary>
    public partial class TestSceneTsgSeasons : OsuTestScene
    {
        private readonly List<int?> asked = new List<int?>();

        private static readonly List<APISeason> seasons = new List<APISeason>
        {
            new APISeason { Number = 1, Now = true, StartsAt = new DateTimeOffset(2026, 12, 27, 15, 0, 0, TimeSpan.Zero), EndsAt = new DateTimeOffset(2027, 3, 31, 22, 0, 0, TimeSpan.Zero) },
            new APISeason { StartsAt = new DateTimeOffset(2026, 12, 23, 15, 0, 0, TimeSpan.Zero), EndsAt = new DateTimeOffset(2026, 12, 27, 15, 0, 0, TimeSpan.Zero) },
        };

        private bool shown(string text) => this.ChildrenOfType<OsuSpriteText>().Any(t => t.IsPresent && t.Text.ToString() == TsgText.Of(text).ToString());

        [SetUp]
        public void SetUp() => Schedule(() =>
        {
            asked.Clear();
            Clear();
            ((DummyAPIAccess)API).HandleRequest = request =>
            {
                switch (request)
                {
                    case GetUserRankingsRequest rankings:
                        asked.Add(rankings.Season);
                        rankings.TriggerSuccess(new GetTopUsersResponse
                        {
                            Seasons = rankings.Type == UserRankingsType.Cheat ? seasons : null,
                            Season = rankings.Season ?? 1,
                            Users = new List<UserStatistics> { new UserStatistics { User = new APIUser { Id = 5, Username = rankings.Season == 0 ? @"Before" : @"Now" }, PP = 100, GlobalRank = 1 } },
                        });
                        return true;

                    case GetTiltRankingRequest tilt:
                        bool old = tilt.CompletionState != APIRequestCompletionState.Failed && asked.Count > 0;
                        asked.Add(old ? 0 : null);
                        tilt.TriggerSuccess(new APITiltRanking
                        {
                            Seasons = seasons,
                            Season = old ? 0 : 1,
                            Ranking = old
                                ? new List<APITiltRanking.Entry>
                                {
                                    new APITiltRanking.Entry { User = new APIUser { Id = 5, Username = @"MarShy" }, Nerves = 120, Won = 5, Lost = 1 },
                                    new APITiltRanking.Entry { User = new APIUser { Id = 3, Username = @"Python-" }, Nerves = 60, Won = 2, Lost = 3 },
                                }
                                : new List<APITiltRanking.Entry>(),
                        });
                        return true;
                }

                return false;
            };
        });

        private void choose(int number) => AddStep($"season {number}", () =>
        {
            var dropdown = this.ChildrenOfType<SeasonDropdown>().Single();
            dropdown.Current.Value = dropdown.Items.Single(s => s.Number == number);
        });

        [Test]
        public void TestCheat()
        {
            RankingsOverlay overlay = null!;

            AddStep("open", () =>
            {
                Child = overlay = new RankingsOverlay();
                overlay.Show();
            });
            AddUntilStep("no seasons in the normal one", () => shown(@"Now") && !this.ChildrenOfType<SeasonDropdown>().Any());
            AddStep("cheat", () => overlay.Header.Current.Value = RankingsScope.Cheat);
            AddUntilStep("this season", () => this.ChildrenOfType<SeasonDropdown>().SingleOrDefault()?.Current.Value.Number, () => Is.EqualTo(1));
            choose(0);
            AddUntilStep("the past one", () => asked.Last() == 0 && this.ChildrenOfType<PerformanceTable>().Any() && this.ChildrenOfType<SeasonDropdown>().SingleOrDefault()?.Current.Value.Number == 0);
            AddAssert("asked once for each", () => asked.Count, () => Is.EqualTo(3));
        }

        [Test]
        public void TestTilt()
        {
            AddStep("open", () =>
            {
                TiltRanking ranking;
                Child = new DependencyProvidingContainer
                {
                    RelativeSizeAxes = Axes.Both,
                    CachedDependencies = new (Type, object)[] { (typeof(OverlayColourProvider), new OverlayColourProvider(OverlayColourScheme.Pink)) },
                    Child = new Container { Width = 800, AutoSizeAxes = Axes.Y, Child = ranking = new TiltRanking() },
                };
                ranking.OnLoadComplete += _ => ranking.ShowSeason();
            });
            AddUntilStep("nobody yet", () => this.ChildrenOfType<SeasonDropdown>().Any());
            choose(0);
            AddUntilStep("the past one", () => shown(@"MarShy") && shown(@"#2"));
        }

        [Test]
        public void TestSeasonOfAPlay()
        {
            AddStep("two plays", () => Child = new DependencyProvidingContainer
            {
                RelativeSizeAxes = Axes.Both,
                CachedDependencies = new (Type, object)[] { (typeof(OverlayColourProvider), new OverlayColourProvider(OverlayColourScheme.Pink)) },
                Child = new FillFlowContainer { RelativeSizeAxes = Axes.X, AutoSizeAxes = Axes.Y, Children = new[] { play(0), play(null) } },
            });
            AddUntilStep("said once", () => this.ChildrenOfType<OsuSpriteText>().Count(t => t.Text.ToString() == TsgText.Of(@"season {0}", 0).ToString()), () => Is.EqualTo(1));
        }

        private static Drawable play(int? season) => new DrawableProfileScore(new SoloScoreInfo
        {
            PP = 1047.21, Rank = ScoreRank.SH, Season = season, EndedAt = DateTimeOffset.Now, Accuracy = 0.98,
            Beatmap = new APIBeatmap { BeatmapSet = new APIBeatmapSet { Title = @"JUSTadICE", Artist = @"Oishi Masayoshi" }, DifficultyName = @"Extreme" },
        });
    }
}
