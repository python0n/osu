// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using osu.Framework.Allocation;
using osu.Framework.Audio;
using osu.Framework.Extensions;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Containers;
using osu.Framework.Platform;
using osu.Framework.Testing;
using osu.Game.Beatmaps;
using osu.Game.Graphics.Sprites;
using osu.Game.Rulesets;
using osu.Game.Rulesets.Mods;
using osu.Game.Rulesets.Osu;
using osu.Game.Rulesets.Osu.Mods;
using osu.Game.Rulesets.Scoring;
using osu.Game.Rulesets.Scoring.Legacy;
using osu.Game.Scoring;
using osu.Game.Screens.Ranking.Statistics;
using osu.Game.Tests.Resources;

namespace osu.Game.Tests.Visual.Ranking
{
    public partial class TestScenePerformanceBreakdownChart : OsuTestScene
    {
        private BeatmapManager beatmaps = null!;
        private BeatmapDifficultyCache difficultyCache = null!;

        [BackgroundDependencyLoader]
        private void load(GameHost host, AudioManager audio)
        {
            Dependencies.Cache(new RealmRulesetStore(Realm));
            Dependencies.Cache(beatmaps = new BeatmapManager(LocalStorage, Realm, null, audio, Resources, host, Beatmap.Default));
            Dependencies.Cache(difficultyCache = new BeatmapDifficultyCache());
            Dependencies.Cache(Realm);
            base.Content.Add(difficultyCache);
        }

        [Test]
        public void TestNumbersOfServer()
        {
            ScoreInfo score = null!;
            (ServerPerformance.Parts Achieved, ServerPerformance.Parts Maximum)? counted = null;

            AddStep("import map", () => beatmaps.Import(TestResources.GetQuickTestBeatmapForImport()).WaitSafely());
            AddStep("create score", () =>
            {
                var map = beatmaps.GetAllUsableBeatmapSets().First().Beatmaps.First(b => b.Ruleset.OnlineID == 0);
                int objects = map.TotalObjectCount;

                score = new ScoreInfo(map, new OsuRuleset().RulesetInfo)
                {
                    Mods = new Mod[] { new OsuModDoubleTime() },
                    MaxCombo = objects / 2,
                    Statistics = new Dictionary<HitResult, int> { [HitResult.Great] = objects - 6, [HitResult.Ok] = 5, [HitResult.Miss] = 1 },
                    MaximumStatistics = new Dictionary<HitResult, int> { [HitResult.Great] = objects },
                };
                counted = ServerPerformance.CountBreakdown(beatmaps, score);
                TestContext.Out.WriteLine($"{counted?.Achieved.Total} of {counted?.Maximum.Total}");

                Child = new Container
                {
                    Anchor = Anchor.Centre,
                    Origin = Anchor.Centre,
                    Width = 700,
                    AutoSizeAxes = Axes.Y,
                    Child = new PerformanceBreakdownChart(score) { RelativeSizeAxes = Axes.X, AutoSizeAxes = Axes.Y },
                };
            });

            AddUntilStep("chart shown", () => texts().Contains("Aim"));
            AddStep("print", () => TestContext.Out.WriteLine(string.Join(" | ", texts())));
            AddAssert("totals of the server", () => counted == null
                                                    || (texts().Contains($"{counted.Value.Achieved.Total:N0}") && texts().Contains($"{counted.Value.Maximum.Total:N0}")));
            AddAssert("only parts of the server", () => counted == null || !texts().Contains("Reading"));

            string[] texts() => this.ChildrenOfType<PerformanceBreakdownChart>().Single().ChildrenOfType<OsuSpriteText>().Select(t => t.Text.ToString()).ToArray();
        }
    }
}
