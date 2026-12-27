// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using MessagePack;
using NUnit.Framework;
using osu.Game.Online;
using osu.Game.Online.Spectator;
using osu.Game.Replays.Legacy;
using osu.Game.Rulesets.Osu;
using osu.Game.Rulesets.Scoring;
using osu.Game.Scoring;

namespace osu.Game.Tests.Online
{
    /// <summary>
    /// Players of stable see the health of somebody who plays in lazer, and that they failed.
    /// </summary>
    [TestFixture]
    public class TsgFrameHeaderTest
    {
        [Test]
        public void TestHealth()
        {
            var ruleset = new OsuRuleset();
            var health = new DrainingHealthProcessor(0);
            var score = new ScoreInfo { Ruleset = ruleset.RulesetInfo };

            health.Health.Value = 0.5;
            Assert.That(sent(score, ruleset, health).Header, Has.Property(nameof(FrameHeader.Health)).EqualTo(0.5).And.Property(nameof(FrameHeader.Failed)).EqualTo(false));

            health.TriggerFailure();
            Assert.That(sent(score, ruleset, health).Header.Failed, Is.True);

            Assert.That(sent(score, ruleset, null).Header.Health, Is.Null);
        }

        private static FrameDataBundle sent(ScoreInfo score, OsuRuleset ruleset, HealthProcessor? health)
        {
            var bundle = new FrameDataBundle(score, new ScoreProcessor(ruleset), new[] { new LegacyReplayFrame(1, 2, 3, ReplayButtonState.None) }, health);
            byte[] data = MessagePackSerializer.Serialize(bundle, SignalRUnionWorkaroundResolver.OPTIONS);
            return MessagePackSerializer.Deserialize<FrameDataBundle>(data, SignalRUnionWorkaroundResolver.OPTIONS);
        }
    }
}
