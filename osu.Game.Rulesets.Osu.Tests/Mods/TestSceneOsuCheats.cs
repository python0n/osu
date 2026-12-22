// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using osu.Framework.Testing;
using osu.Game.Beatmaps;
using osu.Game.Rulesets.Mods;
using osu.Game.Rulesets.Objects.Types;
using osu.Game.Rulesets.Objects;
using osu.Game.Rulesets.Osu.Mods;
using osu.Game.Rulesets.Osu.Objects;
using osu.Game.Rulesets.Osu.Objects.Drawables;
using osu.Game.Rulesets.Osu.UI;
using osu.Game.Rulesets.Scoring;
using osu.Game.Screens.Play;
using osuTK;

namespace osu.Game.Rulesets.Osu.Tests.Mods
{
    public partial class TestSceneOsuCheats : OsuModTestScene
    {
        private static readonly Vector2 centre = new Vector2(256, 192);

        private static IBeatmap circleAt(double time) => new Beatmap
        {
            HitObjects = new List<HitObject> { new HitCircle { StartTime = time, Position = centre } }
        };

        // the circle has a radius of 32, relax clicks as soon as the cursor is over it.
        [TestCase(AimAssistType.V1, 1f, 60, true)]
        [TestCase(AimAssistType.V2, 1f, 60, true)]
        [TestCase(AimAssistType.V2, 1f, 200, false)]
        [TestCase(AimAssistType.V2, 0f, 60, false)]
        [TestCase(AimAssistType.V3, 1f, 60, true)]
        [TestCase(AimAssistType.Correction, 0.6f, 45, true)]
        [TestCase(AimAssistType.Correction, 0.2f, 45, false)]
        public void TestAimAssist(AimAssistType type, float power, float distance, bool hits)
        {
            CreateModTest(new ModTestData
            {
                Autoplay = false,
                CreateBeatmap = () => circleAt(2500),
                Mods = new Mod[] { new OsuModRelax(), new OsuModAimAssist { AssistType = { Value = type }, Power = { Value = power } } },
                PassCondition = () => (Player.ScoreProcessor.HighestCombo.Value == (hits ? 1 : 0)) && Player.ScoreProcessor.HasCompleted.Value,
            });

            int i = 0;
            AddRepeatStep("move around the circle", () => InputManager.MoveMouseTo(playfield.GamefieldToScreenSpace(centre + new Vector2(distance, i++ % 2 == 0 ? -4 : 4))), 14);
        }

        [Test]
        public void TestSliderAssist()
        {
            CreateModTest(new ModTestData
            {
                Autoplay = false,
                CreateBeatmap = () => new Beatmap
                {
                    HitObjects = new List<HitObject>
                    {
                        new Slider { StartTime = 2500, Position = new Vector2(100, 192), Path = new SliderPath(PathType.LINEAR, new[] { Vector2.Zero, new Vector2(120, 0) }) }
                    }
                },
                Mods = new Mod[] { new OsuModRelax(), new OsuModAimAssist { Power = { Value = 1 }, SliderPower = { Value = 1 } } },
                PassCondition = () => Player.ScoreProcessor.HasCompleted.Value && Player.ScoreProcessor.Statistics.GetValueOrDefault(HitResult.Great) == 1
                                                                                && Player.ScoreProcessor.Statistics.GetValueOrDefault(HitResult.SliderTailHit) == 1,
            });
            // stays half way next to the slider.
            AddStep("move", () => InputManager.MoveMouseTo(playfield.GamefieldToScreenSpace(new Vector2(160, 250))));
        }

        [Test]
        public void TestReplayKeepsHelpedCursor()
        {
            CreateModTest(new ModTestData
            {
                Autoplay = false,
                CreateBeatmap = () => circleAt(2500),
                Mods = new Mod[] { new OsuModRelax(), new OsuModAimAssist { Power = { Value = 1 } } },
                PassCondition = () => Player.Score.Replay.Frames.OfType<Replays.OsuReplayFrame>().Any(f => f.Time > 2300 && Vector2.Distance(f.Position, centre) < 32),
            });
            AddStep("move", () => InputManager.MoveMouseTo(playfield.GamefieldToScreenSpace(centre + new Vector2(60, 0))));
        }

        [Test]
        public void TestRemovers([Values] bool removed) => CreateModTest(new ModTestData
        {
            Autoplay = false,
            CreateBeatmap = () => circleAt(5000),
            Mods = removed
                ? new Mod[] { new OsuModHidden(), new OsuModFlashlight(), new OsuModHiddenRemover(), new OsuModFlashlightRemover() }
                : new Mod[] { new OsuModHidden(), new OsuModFlashlight() },
            PassCondition = () =>
            {
                var circle = Player.ChildrenOfType<DrawableHitCircle>().SingleOrDefault();
                return circle?.IsLoaded == true && Player.GameplayClockContainer.CurrentTime > 4400
                                               && (circle.ApproachCircle.Alpha > 0) == removed
                                               && (Player.ChildrenOfType<ModFlashlight<OsuHitObject>.Flashlight>().Any() != removed)
                                               && Player.Score.ScoreInfo.Mods.OfType<ModHidden>().Any() && Player.Score.ScoreInfo.Mods.OfType<ModFlashlight>().Any();
            }
        });

        [TestCase(true, 750)]
        [TestCase(false, 600)]
        public void TestApproachRate(bool keep, double preempt)
        {
            Mod[] mods = { new OsuModApproachRateChanger { ApproachRate = { Value = 9 }, KeepWithSpeed = { Value = keep } }, new OsuModTimewarp { SpeedChange = { Value = 1.25 } }, new OsuModHardRock() };
            var playable = CreateWorkingBeatmap(circleAt(1000)).GetPlayableBeatmap(new OsuRuleset().RulesetInfo, mods);
            Assert.That(((OsuHitObject)playable.HitObjects[0]).TimePreempt, Is.EqualTo(preempt).Within(1));
        }

        [Test]
        public void TestTimewarpAddsUpWithDoubleTime()
        {
            Mod[] mods = { new OsuModDoubleTime(), new OsuModTimewarp { SpeedChange = { Value = 0.8 } } };
            Assert.That(osu.Game.Utils.ModUtils.CheckCompatibleSet(mods), Is.True);
            CreateModTest(new ModTestData
            {
                Autoplay = false,
                CreateBeatmap = () => circleAt(3000),
                Mods = mods,
                PassCondition = () => System.Math.Abs(Player.GameplayClockContainer.GetTrueGameplayRate() - 1.2) < 0.001 && Player.GameplayClockContainer.CurrentTime > 500,
            });
        }

        [Test]
        public void TestDifficultyCountsOnlySpeed()
        {
            var objects = Enumerable.Range(0, 60).Select(i => (HitObject)new HitCircle { StartTime = 1000 + i * 200, Position = new Vector2(i % 2 * 300, i % 3 * 100) }).ToList();
            var map = CreateWorkingBeatmap(new Beatmap { HitObjects = objects });

            double stars(params Mod[] mods) => new OsuRuleset().CreateDifficultyCalculator(map).Calculate(mods).StarRating;

            Assert.That(stars(new OsuModHidden(), new OsuModHiddenRemover(), new OsuModAimAssist(), new OsuModApproachRateChanger { ApproachRate = { Value = 3 } }), Is.EqualTo(stars(new OsuModHidden())));
            Assert.That(stars(new OsuModTimewarp { SpeedChange = { Value = 1.5 } }), Is.EqualTo(stars(new OsuModDoubleTime())).Within(0.0001));
            Assert.That(stars(new OsuModTimewarp { SpeedChange = { Value = 0.5 } }), Is.LessThan(stars() * 0.8));
        }

        private OsuPlayfield playfield => (OsuPlayfield)Player.DrawableRuleset.Playfield;
    }
}
