// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using System.Linq;
using osu.Framework.Allocation;
using osu.Framework.Graphics;
using osu.Framework.Input;
using osu.Framework.Input.Bindings;
using osu.Framework.Input.Events;
using osu.Framework.Input.StateChanges;
using osu.Framework.Lists;
using osu.Framework.Localisation;
using osu.Game.Input.Bindings;
using osu.Game.Localisation;
using osu.Game.Localisation.Osu;
using osu.Game.Rulesets.Osu.Objects.Drawables;
using osu.Game.Rulesets.Osu.UI;
using osu.Game.Rulesets.UI;
using osuTK;

namespace osu.Game.Rulesets.Osu
{
    public partial class OsuInputManager : RulesetInputManager<OsuAction>
    {
        public SlimReadOnlyListWrapper<OsuAction> PressedActions => KeyBindingContainer.PressedActions;

        /// <summary>
        /// Whether gameplay input buttons should be allowed.
        /// Defaults to <c>true</c>, generally used for mods like Relax which turn off main inputs.
        /// </summary>
        /// <remarks>
        /// Of note, auxiliary inputs like the "smoke" key are left usable.
        /// </remarks>
        public bool AllowGameplayInputs
        {
            get => ((OsuKeyBindingContainer)KeyBindingContainer).AllowGameplayInputs;
            set => ((OsuKeyBindingContainer)KeyBindingContainer).AllowGameplayInputs = value;
        }

        /// <summary>
        /// Whether the user's cursor movement events should be accepted.
        /// Can be used to block only movement while still accepting button input.
        /// </summary>
        public bool AllowUserCursorMovement { get; set; } = true;

        protected override KeyBindingContainer<OsuAction> CreateKeyBindingContainer(RulesetInfo ruleset, int variant, SimultaneousBindingMode unique)
            => new OsuKeyBindingContainer(ruleset, variant, unique);

        public bool CheckScreenSpaceActionPressJudgeable(Vector2 screenSpacePosition) =>
            // This is a very naive but simple approach.
            //
            // Based on user feedback of more nuanced scenarios (where touch doesn't behave as expected),
            // this can be expanded to a more complex implementation, but I'd still want to keep it as simple as we can.
            NonPositionalInputQueue.OfType<DrawableHitCircle.HitReceptor>().Any(c => c.CanBeHit() && c.ReceivePositionalInputAt(screenSpacePosition));

        public OsuInputManager(RulesetInfo ruleset)
            : base(ruleset, 0, SimultaneousBindingMode.Unique)
        {
        }

        [BackgroundDependencyLoader]
        private void load()
        {
            Add(new OsuTouchInputMapper(this) { RelativeSizeAxes = Axes.Both });
        }

        /// <summary>
        /// Where the cursor should be for a position of the user's own cursor. Used by the aim assist, <c>null</c> when there is none.
        /// </summary>
        public Func<Vector2, Vector2>? CursorAssist { get; set; }

        private InputManager? parentInputManager;

        /// <summary>
        /// The position of the user's own cursor, <c>null</c> when it should not be changed (in a replay, a menu, or with touch input).
        /// </summary>
        public Vector2? RawCursorPosition
        {
            get
            {
                if (!UseParentInput || !AllowUserCursorMovement)
                    return null;

                parentInputManager ??= GetContainingInputManager();
                var mouse = parentInputManager?.CurrentState.Mouse;

                return mouse == null || mouse.LastSource is ISourcedFromTouch ? null : mouse.Position;
            }
        }

        public void UpdateAssistedCursor()
        {
            if (CursorAssist == null || RawCursorPosition is not Vector2 raw)
                return;

            var assisted = CursorAssist(raw);

            if (assisted != CurrentState.Mouse.Position)
                new MousePositionAbsoluteInput { Position = assisted }.Apply(CurrentState, this);
        }

        /// <summary>
        /// TSG: how many movements of the cursor are always handled between two updates.
        /// </summary>
        private const int max_exact_movements = 16;

        /// <summary>
        /// TSG: past <see cref="max_exact_movements"/>, movements shorter than this (in screen pixels) are joined into one.
        /// </summary>
        private const float min_movement_distance = 40;

        private int movementsSinceUpdate;
        private Vector2 lastHandledPosition;
        private MouseMoveEvent? pendingMovement;

        protected override void Update()
        {
            handlePendingMovement();
            movementsSinceUpdate = 0;

            base.Update();
        }

        protected override bool Handle(UIEvent e)
        {
            // Each movement goes through all objects on the screen. With hundreds of them (aspire maps) handling a thousand movements a second takes longer than a second,
            // so every frame leaves more movements for the next one than it had itself. Once a frame has got that long, small movements are joined.
            // Nothing is lost: the last position is always handled, and always before a press of a key.
            if (e is MouseMoveEvent movement)
            {
                if (movementsSinceUpdate >= max_exact_movements && (movement.ScreenSpaceMousePosition - lastHandledPosition).LengthSquared < min_movement_distance * min_movement_distance)
                {
                    pendingMovement = movement;
                    return false;
                }

                pendingMovement = null;
                lastHandledPosition = movement.ScreenSpaceMousePosition;
                movementsSinceUpdate++;
            }
            else
                handlePendingMovement();

            return handleEvent(e);
        }

        private void handlePendingMovement()
        {
            if (pendingMovement == null)
                return;

            var movement = pendingMovement;
            pendingMovement = null;

            lastHandledPosition = movement.ScreenSpaceMousePosition;
            handleEvent(movement);
        }

        private bool handleEvent(UIEvent e)
        {
            if ((e is MouseMoveEvent || e is TouchMoveEvent) && !AllowUserCursorMovement) return false;

            if (e is MouseMoveEvent && CursorAssist != null && RawCursorPosition != null)
            {
                UpdateAssistedCursor();
                return false;
            }

            return base.Handle(e);
        }

        private partial class OsuKeyBindingContainer : RulesetKeyBindingContainer
        {
            private bool allowGameplayInputs = true;

            /// <summary>
            /// Whether gameplay input buttons should be allowed.
            /// Defaults to <c>true</c>, generally used for mods like Relax which turn off main inputs.
            /// </summary>
            /// <remarks>
            /// Of note, auxiliary inputs like the "smoke" key are left usable.
            /// </remarks>
            public bool AllowGameplayInputs
            {
                get => allowGameplayInputs;
                set
                {
                    allowGameplayInputs = value;
                    ReloadMappings();
                }
            }

            public OsuKeyBindingContainer(RulesetInfo ruleset, int variant, SimultaneousBindingMode unique)
                : base(ruleset, variant, unique)
            {
            }

            protected override void ReloadMappings(IQueryable<RealmKeyBinding> realmKeyBindings)
            {
                base.ReloadMappings(realmKeyBindings);

                if (!AllowGameplayInputs)
                    KeyBindings = KeyBindings.Where(static b => b.GetAction<OsuAction>() == OsuAction.Smoke).ToList();
            }
        }
    }

    public enum OsuAction
    {
        [LocalisableDescription(typeof(ActionStrings), nameof(ActionStrings.LeftButton))]
        LeftButton,

        [LocalisableDescription(typeof(ActionStrings), nameof(ActionStrings.RightButton))]
        RightButton,

        [LocalisableDescription(typeof(ActionStrings), nameof(ActionStrings.Smoke))]
        Smoke,

        [LocalisableDescription(typeof(OsuEditorStrings), nameof(OsuEditorStrings.HitCircleTool))]
        EditorHitCircleTool = 10000,

        [LocalisableDescription(typeof(OsuEditorStrings), nameof(OsuEditorStrings.SliderTool))]
        EditorSliderTool,

        [LocalisableDescription(typeof(OsuEditorStrings), nameof(OsuEditorStrings.SpinnerTool))]
        EditorSpinnerTool,

        [LocalisableDescription(typeof(OsuEditorStrings), nameof(OsuEditorStrings.GridFromPointsTool))]
        EditorGridFromPointsTool,

        [LocalisableDescription(typeof(OsuEditorStrings), nameof(OsuEditorStrings.ToggleGridSnap))]
        EditorToggleGridSnap,

        [LocalisableDescription(typeof(EditorStrings), nameof(EditorStrings.ToggleDistanceSnap))]
        EditorToggleDistanceSnap,
    }
}
