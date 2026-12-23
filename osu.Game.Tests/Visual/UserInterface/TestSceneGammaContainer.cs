// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System.Linq;
using NUnit.Framework;
using osu.Framework.Allocation;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Containers;
using osu.Framework.Graphics.Shapes;
using osu.Framework.Testing;
using osu.Game.Configuration;
using osu.Game.Graphics;
using osu.Game.Graphics.Containers;

namespace osu.Game.Tests.Visual.UserInterface
{
    public partial class TestSceneGammaContainer : OsuTestScene
    {
        [Resolved]
        private OsuConfigManager config { get; set; } = null!;

        private GammaContainer container = null!;

        [SetUpSteps]
        public void SetUpSteps()
        {
            AddStep("defaults", () =>
            {
                config.SetValue(OsuSetting.Gamma, 1f);
                config.SetValue(OsuSetting.GammaOnlyInGameplay, false);
            });
            AddStep("create", () => Child = container = new GammaContainer
            {
                RelativeSizeAxes = Axes.Both,
                Child = new FillFlowContainer
                {
                    AutoSizeAxes = Axes.Both,
                    ChildrenEnumerable = Enumerable.Range(0, 11).Select(i => new Box { Width = 50, Height = 200, Colour = OsuColour.Gray(i / 10f) }),
                },
            });
            AddUntilStep("loaded", () => container.IsLoaded);
        }

        [TearDownSteps]
        public void TearDownSteps() => AddStep("defaults", () =>
        {
            config.SetValue(OsuSetting.Gamma, 1f);
            config.SetValue(OsuSetting.GammaOnlyInGameplay, false);
        });

        [Test]
        public void TestGamma()
        {
            AddAssert("nothing changed", () => container.CurrentGamma, () => Is.EqualTo(1));
            AddStep("brighter", () => config.SetValue(OsuSetting.Gamma, 1.5f));
            AddAssert("applied", () => container.CurrentGamma, () => Is.EqualTo(1.5f));
            AddStep("darker", () => config.SetValue(OsuSetting.Gamma, 0.5f));
            AddAssert("applied", () => container.CurrentGamma, () => Is.EqualTo(0.5f));
        }

        [Test]
        public void TestOnlyInGameplay()
        {
            AddStep("set", () =>
            {
                config.SetValue(OsuSetting.Gamma, 1.5f);
                config.SetValue(OsuSetting.GammaOnlyInGameplay, true);
            });
            AddAssert("not in menus", () => container.CurrentGamma, () => Is.EqualTo(1));
            AddStep("play", () => container.InGameplay.Value = true);
            AddAssert("applied", () => container.CurrentGamma, () => Is.EqualTo(1.5f));
            AddStep("leave", () => container.InGameplay.Value = false);
            AddAssert("not in menus", () => container.CurrentGamma, () => Is.EqualTo(1));
        }
    }
}
