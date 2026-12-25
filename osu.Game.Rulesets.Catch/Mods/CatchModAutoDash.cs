// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using System.Collections.Generic;
using System.Linq;
using osu.Framework.Graphics.Sprites;
using osu.Framework.Localisation;
using osu.Game.Graphics;
using osu.Game.Rulesets.Catch.Objects;
using osu.Game.Rulesets.Catch.UI;
using osu.Game.Rulesets.Mods;
using osu.Game.Rulesets.UI;
using osu.Game.Screens.Play;

namespace osu.Game.Rulesets.Catch.Mods
{
    /// <summary>
    /// Holds the dash key whenever walking would be too slow. The player only chooses the direction. The key of the player still works.
    /// </summary>
    public class CatchModAutoDash : Mod, ICheatMod, IUpdatableByPlayfield, IApplicableToDrawableRuleset<CatchHitObject>, IApplicableToPlayer, IInputTranslator<CatchAction>
    {
        public override string Name => "Auto Dash";
        public override string Acronym => "ADC";
        public override IconUsage? Icon => OsuIcon.ModTsgRelaxCheat;
        public override ModType Type => ModType.Cheats;
        public override LocalisableString Description => "One key less to think about.";
        public override bool Ranked => true; // in rankings of its own
        public override bool ValidForMultiplayer => false;
        public override bool ValidForMultiplayerAsFreeMod => false;
        public override Type[] IncompatibleMods => new[] { typeof(ModRelax), typeof(ModAutoplay), typeof(CatchModMovingFast) };

        /// <summary>The part of the plate which is counted on, so that fruit does not land right on its edge.</summary>
        private const float safe_plate = 0.7f;

        private CatchInputManager inputManager = null!;
        private CatchPlayfield playfield = null!;
        private bool active;

        /// <summary>How many keys the player holds for every action.</summary>
        private readonly Dictionary<CatchAction, int> held = new Dictionary<CatchAction, int>();

        private bool dashing;

        public void ApplyToDrawableRuleset(DrawableRuleset<CatchHitObject> drawableRuleset)
        {
            inputManager = ((DrawableCatchRuleset)drawableRuleset).KeyBindingInputManager;
            playfield = (CatchPlayfield)drawableRuleset.Playfield;
        }

        public void ApplyToPlayer(Player player)
        {
            // a replay already has the dashes in it.
            active = inputManager.ReplayInputHandler == null;

            if (active)
                inputManager.InputTranslator = this;
        }

        public void OnKeyPressed(CatchAction key)
        {
            held[key] = held.GetValueOrDefault(key) + 1;

            if (key != CatchAction.Dash)
                inputManager.PressTranslated(key);
        }

        public void OnKeyReleased(CatchAction key)
        {
            held[key] = Math.Max(0, held.GetValueOrDefault(key) - 1);

            if (key != CatchAction.Dash && held[key] == 0)
                inputManager.ReleaseTranslated(key);
        }

        public void Update(Playfield _)
        {
            if (!active)
                return;

            bool wanted = held.GetValueOrDefault(CatchAction.Dash) > 0 || walkingIsTooSlow();

            if (wanted == dashing)
                return;

            dashing = wanted;

            if (dashing)
                inputManager.PressTranslated(CatchAction.Dash);
            else
                inputManager.ReleaseTranslated(CatchAction.Dash);
        }

        private bool walkingIsTooSlow()
        {
            int direction = playfield.CatcherArea.CurrentDirection;
            var catcher = playfield.Catcher;

            if (direction == 0 || playfield.GetTargets().FirstOrDefault() is not PalpableCatchHitObject target)
                return false;

            // still to go until the target would land on the plate.
            float distance = (target.EffectiveX - catcher.X) * direction - catcher.CatchWidth / 2 * safe_plate;

            if (distance <= 0)
                return false;

            // twice as fast with a dash, and a hyperdash multiplies both.
            double walkingSpeed = catcher.Speed * (catcher.Dashing ? Catcher.BASE_WALK_SPEED / Catcher.BASE_DASH_SPEED : 1);
            double walked = walkingSpeed * Math.Max(0, target.StartTime - playfield.Time.Current);

            // once dashing, until there is enough time again. Otherwise the key would be pressed and released all the time.
            return distance > walked * (dashing ? 0.6 : 0.95);
        }
    }
}
