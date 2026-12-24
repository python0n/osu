// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using NUnit.Framework;
using osu.Game.Rulesets.UI;

namespace osu.Game.Tests.NonVisual
{
    [TestFixture]
    public class ReferenceTimeValidatorTest
    {
        [TestCase(1)]
        [TestCase(1.5)]
        [TestCase(0.5)]
        public void TestSlowFramesAreValid(double rate)
        {
            var validator = new ReferenceTimeValidator();

            // frames get longer and longer, like on a map which is too heavy for the computer.
            double real = 0;

            for (double frame = 10; frame < 4000; frame *= 1.5)
            {
                real += frame;
                Assert.That(validator.Validate(real * rate, real, rate), Is.True);
            }
        }

        [TestCase(5000)]
        [TestCase(-5000)]
        public void TestJumpIsInvalidUntilClockComesBack(double jump)
        {
            var validator = new ReferenceTimeValidator();

            Assert.That(validator.Validate(1000, 1000, 1), Is.True);

            for (int i = 1; i <= 100; i++)
                Assert.That(validator.Validate(1000 + i * 16 + jump, 1000 + i * 16, 1), Is.False);

            Assert.That(validator.Validate(2700, 2700, 1), Is.True);
        }

        [Test]
        public void TestResetAcceptsAnyTime()
        {
            var validator = new ReferenceTimeValidator();

            Assert.That(validator.Validate(1000, 1000, 1), Is.True);
            Assert.That(validator.Validate(1000, 60000, 1), Is.False);

            validator.Reset();
            Assert.That(validator.Validate(1000, 60000, 1), Is.True);
        }
    }
}
