// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using NUnit.Framework;
using osu.Game.Beatmaps;
using osu.Game.Rulesets.Mods;
using osu.Game.Rulesets.Osu.Mods;
using osu.Game.Tests.Beatmaps;
using osu.Game.Tests.Visual;

namespace osu.Game.Rulesets.Osu.Tests.Mods
{
    /// <summary>
    /// TSG: Relax can't be failed unless the player wants to.
    /// </summary>
    public partial class TestSceneOsuModRelaxFail : PlayerTestScene
    {
        protected override bool HasCustomSteps => true;

        protected override bool AllowFail => true;

        protected override Ruleset CreatePlayerRuleset() => new OsuRuleset();

        protected override IBeatmap CreateBeatmap(RulesetInfo ruleset)
        {
            var beatmap = new TestBeatmap(ruleset) { Difficulty = { DrainRate = 10 } };

            foreach (var hitObject in beatmap.HitObjects)
                hitObject.StartTime /= 4;

            return beatmap;
        }

        [Test]
        public void TestNoFailByDefault()
        {
            start(new OsuModRelax());
            AddUntilStep("no health left", () => Player.HealthProcessor.Health.Value == 0);
            AddWaitStep("wait", 5);
            AddAssert("still playing", () => !Player.GameplayState.HasFailed);
        }

        [Test]
        public void TestFailWhenAllowed()
        {
            start(new OsuModRelax { AllowFailing = { Value = true } });
            AddUntilStep("failed", () => Player.GameplayState.HasFailed);
        }

        [Test]
        public void TestSuddenDeath()
        {
            start(new OsuModRelax(), new OsuModSuddenDeath());
            AddUntilStep("failed", () => Player.GameplayState.HasFailed);
        }

        private void start(params Mod[] mods)
        {
            AddStep("load player", () => LoadPlayer(mods));
            AddUntilStep("player loaded", () => Player.IsLoaded && Player.Alpha == 1);
        }
    }
}
