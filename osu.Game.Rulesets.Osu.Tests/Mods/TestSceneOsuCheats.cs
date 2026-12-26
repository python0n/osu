// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using osu.Framework.Testing;
using osu.Game.Beatmaps;
using osu.Game.Rulesets.Mods;
using osu.Game.Rulesets.Objects;
using osu.Game.Rulesets.Objects.Types;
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

        // a fast slider of 200 pixels: the ball runs away from a cursor which goes only a part of the way.
        [TestCase(0.5f, 200, true)]
        [TestCase(0f, 200, false)]
        [TestCase(1f, 60, false)]
        public void TestFastSlider(float power, float end, bool kept)
        {
            CreateModTest(new ModTestData
            {
                Autoplay = false,
                CreateBeatmap = () => new Beatmap
                {
                    HitObjects = new List<HitObject>
                    {
                        new Slider { StartTime = 2500, Position = new Vector2(100, 192), SliderVelocityMultiplier = 3, Path = new SliderPath(PathType.LINEAR, new[] { Vector2.Zero, new Vector2(200, 0) }) }
                    }
                },
                Mods = new Mod[] { new OsuModRelax(), new OsuModAimAssist { Power = { Value = 0 }, SliderPower = { Value = power } } },
                PassCondition = () => Player.ScoreProcessor.HasCompleted.Value && Player.ScoreProcessor.Statistics.GetValueOrDefault(HitResult.SliderTailHit) == (kept ? 1 : 0),
            });
            AddStep("on the start", () => InputManager.MoveMouseTo(playfield.GamefieldToScreenSpace(new Vector2(100, 192))));
            AddUntilStep("start hit", () => Player.ScoreProcessor.HighestCombo.Value > 0);
            AddStep("go a part of the way", () => InputManager.MoveMouseTo(playfield.GamefieldToScreenSpace(new Vector2(end, 192))));
        }

        [Test]
        public void TestSliderHelpIsOnlyWhatIsMissing()
        {
            Vector2 keep(float distance, bool tracking, float power) => OsuModAimAssist.KeepOnSlider(new Vector2(distance, 0), Vector2.Zero, 30, tracking, power);

            // close enough, no need to touch the cursor.
            Assert.That(keep(40, true, 0.5f), Is.EqualTo(Vector2.Zero));
            // would break at 72.
            Assert.That(85 + keep(85, true, 0.5f).X, Is.LessThan(60));
            // not following at all.
            Assert.That(keep(160, true, 0.5f), Is.EqualTo(Vector2.Zero));
            Assert.That(keep(85, true, 0), Is.EqualTo(Vector2.Zero));
            // lost it, has to be in the ball again.
            Assert.That(50 + keep(50, false, 0.5f).X, Is.LessThan(30));
            Assert.That(45 + OsuModAimAssist.ReachSliderHead(new Vector2(45, 0), Vector2.Zero, 30, 0.5f).X, Is.LessThan(30));
            Assert.That(OsuModAimAssist.ReachSliderHead(new Vector2(100, 0), Vector2.Zero, 30, 0.5f), Is.EqualTo(Vector2.Zero));
        }

        // 100 ms apart, then a break of a second, then one more.
        [TestCase(RelaxPlaystyle.Mixed, RelaxKey.K1, "LRLRLRLRL")]
        [TestCase(RelaxPlaystyle.Alternate, RelaxKey.K1, "LRLRLRLRL")]
        [TestCase(RelaxPlaystyle.Alternate, RelaxKey.K2, "RLRLRLRLR")]
        [TestCase(RelaxPlaystyle.Singletap, RelaxKey.K2, "RRRRRRRRR")]
        public void TestRelaxStream(RelaxPlaystyle playstyle, RelaxKey key, string keys)
        {
            double[] times = Enumerable.Range(0, 8).Select(i => 2500d + i * 100).Append(4200).ToArray();

            CreateModTest(new ModTestData
            {
                Autoplay = false,
                CreateBeatmap = () => new Beatmap { HitObjects = times.Select(t => (HitObject)new HitCircle { StartTime = t, Position = centre }).ToList() },
                Mods = new Mod[] { new OsuModRelaxCheat { Playstyle = { Value = playstyle }, PrimaryKey = { Value = key } } },
                PassCondition = () => Player.ScoreProcessor.HasCompleted.Value
                                      && Player.ScoreProcessor.Statistics.GetValueOrDefault(HitResult.Great) == 9
                                      && Player.ScoreProcessor.HitEvents.All(e => e.TimeOffset >= 0)
                                      && recordedTaps() == keys,
            });
            AddStep("move", () => InputManager.MoveMouseTo(playfield.GamefieldToScreenSpace(centre)));
        }

        [Test]
        public void TestRelaxSingletapsSlowParts()
        {
            CreateModTest(new ModTestData
            {
                Autoplay = false,
                CreateBeatmap = () => new Beatmap { HitObjects = Enumerable.Range(0, 5).Select(i => (HitObject)new HitCircle { StartTime = 2500 + i * 300, Position = centre }).ToList() },
                Mods = new Mod[] { new OsuModRelaxCheat() },
                PassCondition = () => Player.ScoreProcessor.HasCompleted.Value && recordedTaps() == "LLLLL",
            });
            AddStep("move", () => InputManager.MoveMouseTo(playfield.GamefieldToScreenSpace(centre)));
        }

        [Test]
        public void TestRelaxHoldsSliderAndKeepsNormalScore()
        {
            CreateModTest(new ModTestData
            {
                Autoplay = false,
                CreateBeatmap = () => new Beatmap
                {
                    HitObjects = new List<HitObject>
                    {
                        new Slider { StartTime = 2500, Position = centre, Path = new SliderPath(PathType.LINEAR, new[] { Vector2.Zero, new Vector2(40, 0) }) }
                    }
                },
                Mods = new Mod[] { new OsuModRelaxCheat() },
                PassCondition = () => Player.ScoreProcessor.HasCompleted.Value && Player.ScoreProcessor.Accuracy.Value == 1
                                                                                && Player.ScoreProcessor.Statistics.GetValueOrDefault(HitResult.SliderTailHit) == 1
                                                                                && Player.ScoreProcessor.TotalScore.Value == 500000 && recordedTaps() == "L", // half because of No Fail, which the test adds
            });
            AddStep("move", () => InputManager.MoveMouseTo(playfield.GamefieldToScreenSpace(centre + new Vector2(15, 0))));
        }

        [Test]
        public void TestRelaxDoesNotTapBesideCircle()
        {
            CreateModTest(new ModTestData
            {
                Autoplay = false,
                CreateBeatmap = () => circleAt(2500),
                Mods = new Mod[] { new OsuModRelaxCheat() },
                PassCondition = () => Player.ScoreProcessor.HasCompleted.Value && Player.ScoreProcessor.Statistics.GetValueOrDefault(HitResult.Miss) == 1 && recordedTaps() == "",
            });
            AddStep("move", () => InputManager.MoveMouseTo(playfield.GamefieldToScreenSpace(centre + new Vector2(100, 0))));
        }

        [Test]
        public void TestRelaxCheatIsNotTheMod()
        {
            Assert.That(osu.Game.Utils.ModUtils.CheckCompatibleSet(new Mod[] { new OsuModRelaxCheat(), new OsuModRelax() }), Is.False);
            Assert.That(osu.Game.Utils.ModUtils.CheckCompatibleSet(new Mod[] { new OsuModRelaxCheat(), new OsuModAimAssist(), new OsuModHardRock(), new OsuModDoubleTime() }), Is.True);
        }

        /// <summary>The first key of every tap in the replay. A tap counts only if the keys were up before.</summary>
        private string recordedTaps()
        {
            string taps = string.Empty;
            bool down = false;

            foreach (var frame in Player.Score.Replay.Frames.OfType<Replays.OsuReplayFrame>())
            {
                if (!down && frame.Actions.Count > 0)
                    taps += frame.Actions[0] == OsuAction.LeftButton ? "L" : "R";
                down = frame.Actions.Count > 0;
            }

            return taps;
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

        [TestCase(1.0, false)]
        [TestCase(1.0, true)]
        [TestCase(0.8, false)]
        [TestCase(1.7, false)]
        public void TestTimewarpSetsSpeedOverNightcore(double speed, bool pitch)
        {
            Mod[] mods = { new OsuModTimewarp { SpeedChange = { Value = speed }, AdjustPitch = { Value = pitch } }, new OsuModNightcore() };
            Assert.That(osu.Game.Utils.ModUtils.CheckCompatibleSet(mods), Is.True);
            Assert.That(osu.Game.Utils.ModUtils.CalculateRateWithMods(mods), Is.EqualTo(speed));
            Assert.That(osu.Game.Utils.ModUtils.CalculateRateWithMods(mods.Reverse()), Is.EqualTo(speed));
            CreateModTest(new ModTestData
            {
                Autoplay = false,
                CreateBeatmap = () => circleAt(3000),
                Mods = mods,
                PassCondition = () => System.Math.Abs(Player.GameplayClockContainer.GetTrueGameplayRate() - speed) < 0.001 && Player.GameplayClockContainer.CurrentTime > 500,
            });
        }

        [Test]
        public void TestCheatsDoNotChangeStarsAndPerformance()
        {
            var objects = Enumerable.Range(0, 60).Select(i => (HitObject)new HitCircle { StartTime = 1000 + i * 200, Position = new Vector2(i % 2 * 300, i % 3 * 100) }).ToList();
            var map = CreateWorkingBeatmap(new Beatmap { HitObjects = objects });

            double stars(params Mod[] mods) => new OsuRuleset().CreateDifficultyCalculator(map).Calculate(mods).StarRating;

            Assert.That(stars(new OsuModHidden(), new OsuModHiddenRemover(), new OsuModAimAssist(), new OsuModApproachRateChanger { ApproachRate = { Value = 3 } }), Is.EqualTo(stars(new OsuModHidden())));
            Assert.That(stars(new OsuModTimewarp { SpeedChange = { Value = 1 } }, new OsuModNightcore()), Is.EqualTo(stars(new OsuModNightcore())));
            Assert.That(stars(new OsuModTimewarp { SpeedChange = { Value = 0.5 } }), Is.EqualTo(stars()));

            var score = new osu.Game.Scoring.ScoreInfo(map.BeatmapInfo, new OsuRuleset().RulesetInfo) { MaxCombo = 60, Accuracy = 0.98, Statistics = { [HitResult.Great] = 58, [HitResult.Ok] = 2 } };

            double pp(params Mod[] mods)
            {
                score.Mods = mods;
                return new OsuRuleset().CreatePerformanceCalculator().Calculate(score, new OsuRuleset().CreateDifficultyCalculator(map).Calculate(mods)).Total;
            }

            Assert.That(pp(new OsuModNightcore()), Is.GreaterThan(pp() * 1.2));
            Assert.That(pp(new OsuModNightcore(), new OsuModTimewarp { SpeedChange = { Value = 1 } }), Is.EqualTo(pp(new OsuModNightcore())));
            Assert.That(pp(new OsuModNightcore(), new OsuModTimewarp { SpeedChange = { Value = 0.5 } }, new OsuModAimAssist()), Is.EqualTo(pp(new OsuModNightcore())));
        }

        private OsuPlayfield playfield => (OsuPlayfield)Player.DrawableRuleset.Playfield;
    }
}
