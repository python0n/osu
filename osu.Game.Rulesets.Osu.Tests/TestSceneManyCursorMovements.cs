// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using osu.Framework.Graphics;
using osu.Framework.Input.Events;
using osu.Framework.Testing;
using osu.Game.Tests.Visual;
using osuTK;
using osuTK.Input;

namespace osu.Game.Rulesets.Osu.Tests
{
    /// <summary>
    /// TSG: movements of the cursor are joined when there are too many of them for one frame.
    /// </summary>
    public partial class TestSceneManyCursorMovements : OsuManualInputManagerTestScene
    {
        private MovementReceiver receiver = null!;

        private Vector2 centre => receiver.ScreenSpaceDrawQuad.Centre;

        [SetUpSteps]
        public void SetUpSteps()
        {
            AddStep("create", () => Child = new OsuInputManager(new OsuRuleset().RulesetInfo)
            {
                RelativeSizeAxes = Axes.Both,
                Child = receiver = new MovementReceiver { RelativeSizeAxes = Axes.Both },
            });
            AddUntilStep("loaded", () => receiver.IsLoaded);
            AddStep("move to centre", () => InputManager.MoveMouseTo(centre));
            AddWaitStep("wait", 2);
            AddStep("clear", () => receiver.Movements.Clear());
        }

        [Test]
        public void TestFewMovementsAreAllHandled()
        {
            AddStep("move 10 times", () => move(10, 1));
            AddUntilStep("all handled", () => receiver.Movements.Count, () => Is.EqualTo(10));
        }

        [Test]
        public void TestManySmallMovementsAreJoined()
        {
            AddStep("move 500 times", () => move(500, 0.2f));
            AddUntilStep("last position handled", () => receiver.Movements.LastOrDefault().X, () => Is.EqualTo(centre.X + 100).Within(0.5));
            AddAssert("joined", () => receiver.Movements.Count, () => Is.LessThan(30));
        }

        [Test]
        public void TestLongMovementsAreNotJoined()
        {
            AddStep("move 100 times", () =>
            {
                for (int i = 1; i <= 100; i++)
                    InputManager.MoveMouseTo(centre + new Vector2(i % 2 == 0 ? 0 : 60, 0));
            });
            AddUntilStep("all handled", () => receiver.Movements.Count, () => Is.EqualTo(100));
        }

        [Test]
        public void TestPressHappensAtLastPosition()
        {
            AddStep("move 60 times and click", () =>
            {
                move(60, 0.5f);
                InputManager.Click(MouseButton.Left);
            });
            AddUntilStep("click at the last position", () => receiver.PressedAt?.X, () => Is.EqualTo(centre.X + 30).Within(0.5));
        }

        private void move(int count, float distance)
        {
            for (int i = 1; i <= count; i++)
                InputManager.MoveMouseTo(centre + new Vector2(i * distance, 0));
        }

        private partial class MovementReceiver : Drawable
        {
            public readonly List<Vector2> Movements = new List<Vector2>();
            public Vector2? PressedAt;

            protected override bool OnMouseMove(MouseMoveEvent e)
            {
                Movements.Add(e.ScreenSpaceMousePosition);
                return false;
            }

            protected override bool OnMouseDown(MouseDownEvent e)
            {
                PressedAt = Movements.LastOrDefault();
                return true;
            }
        }
    }
}
