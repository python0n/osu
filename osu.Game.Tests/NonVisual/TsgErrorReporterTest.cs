// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using NUnit.Framework;
using osu.Game.Utils;

namespace osu.Game.Tests.NonVisual
{
    [TestFixture]
    public class TsgErrorReporterTest
    {
        [Test]
        public void TestReportHasNoNameOfTheUser()
        {
            string home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            var report = TsgErrorReporter.CreateReport(new InvalidOperationException($"no file {home}/songs/a.osu"), "An unhandled error has occurred.", "2026.1224.0", $"Map: {home}", new[] { "one", "two" });

            Assert.That(report.Crash);
            Assert.That(report.Type, Is.EqualTo("System.InvalidOperationException"));
            Assert.That(report.Message, Is.EqualTo("An unhandled error has occurred. no file ~/songs/a.osu"));
            Assert.That(report.Stack + report.Context, Does.Not.Contain(home));
            Assert.That(report.Context, Is.EqualTo("Map: ~\n\none\ntwo"));
        }
    }
}
