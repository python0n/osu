// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using System.Collections.Generic;
using System.ComponentModel;
using osu.Framework.Bindables;
using osu.Framework.Extensions;
using osu.Framework.Graphics.Sprites;
using osu.Framework.Localisation;
using osu.Game.Configuration;
using osu.Game.Graphics;
using osu.Game.Rulesets.Catch.Objects;
using osu.Game.Rulesets.Catch.UI;
using osu.Game.Rulesets.Mods;
using osu.Game.Rulesets.UI;
using osu.Game.Screens.Play;

namespace osu.Game.Rulesets.Catch.Mods
{
    /// <summary>
    /// Helps with the position of the catcher. The helped position is the real one: it is in the replay and decides what is caught.
    /// </summary>
    public class CatchModCatchAssist : Mod, ICheatMod, IApplicableToDrawableRuleset<CatchHitObject>, IApplicableToPlayer
    {
        public override string Name => "Catch Assist";
        public override string Acronym => "CAS";
        public override IconUsage? Icon => OsuIcon.ModTsgCatchAssist;
        public override ModType Type => ModType.Cheats;
        public override LocalisableString Description => "The plate knows the way.";
        public override bool Ranked => true; // in rankings of its own
        public override bool ValidForMultiplayer => false;
        public override bool ValidForMultiplayerAsFreeMod => false;
        public override Type[] IncompatibleMods => new[] { typeof(ModRelax), typeof(ModAutoplay) };

        [SettingSource("Type", "Brake: stops you from running past the fruit. Magnet: helps you to get to the best place and to stay there, but you have to move there yourself. Wide plate: also catches fruit next to the plate.", 0)]
        public Bindable<CatchAssistType> AssistType { get; } = new Bindable<CatchAssistType>(CatchAssistType.Magnet);

        [SettingSource("Power", "How strong the help is.", 1)]
        public BindableFloat Power { get; } = new BindableFloat(0.5f) { MinValue = 0, MaxValue = 1, Precision = 0.01f };

        public override IEnumerable<(LocalisableString setting, LocalisableString value)> SettingDescription
        {
            get
            {
                yield return ("Type", AssistType.Value.GetDescription());
                yield return ("Power", $"{Power.Value:P0}");
            }
        }

        /// <summary>How long before its time a fruit starts to matter, in real time.</summary>
        private const double longest_ahead = 600;

        /// <summary>How far from the best place the strongest magnet reaches, in osu! pixels.</summary>
        private const float magnet_reach = 160;

        /// <summary>How much faster the strongest magnet makes the way to the best place, in osu! pixels per millisecond.</summary>
        private const double pull_speed = 0.4;

        /// <summary>For how long the strongest magnet keeps the catcher in the best place, although the player already leaves it, in real time.</summary>
        private const double longest_hold = 150;

        /// <summary>For how long the magnet still helps after the player let the key go, in real time.</summary>
        private const double magnet_memory = 150;

        private CatchPlayfield playfield = null!;
        private CatchInputManager inputManager = null!;
        private CatchHelp help = null!;

        public void ApplyToDrawableRuleset(DrawableRuleset<CatchHitObject> drawableRuleset)
        {
            playfield = (CatchPlayfield)drawableRuleset.Playfield;
            inputManager = ((DrawableCatchRuleset)drawableRuleset).KeyBindingInputManager;
            help = new CatchHelp(new CatchRoute(drawableRuleset.Objects), AssistType.Value, Power.Value);
        }

        public void ApplyToPlayer(Player player)
        {
            // positions in a replay already have the help in them.
            if (inputManager.ReplayInputHandler == null)
            {
                playfield.CatcherArea.MovementAssist = (from, to) => help.Move(
                    from, to, playfield.Time.Current, Math.Abs(playfield.Clock.ElapsedFrameTime), playfield.Clock.Rate, playfield.Catcher.CatchWidth / 2, playfield.Catcher.HyperDashing);
            }
        }

        /// <summary>
        /// The help itself, without the game around it.
        /// </summary>
        public class CatchHelp
        {
            private readonly CatchRoute route;
            private readonly CatchAssistType type;
            private readonly float power;

            private int lastDirection;
            private double lastMovement = double.NegativeInfinity;
            private double heldFor;

            public CatchHelp(CatchRoute route, CatchAssistType type, float power)
            {
                this.route = route;
                this.type = type;
                this.power = power;
            }

            /// <summary>
            /// Where the catcher goes when the player moves it from one position to another.
            /// </summary>
            public float Move(float from, float to, double time, double elapsed, double rate, float plate, bool hyperDashing)
            {
                var due = route.TakeDue(time);

                if (power == 0)
                    return to;

                if (type == CatchAssistType.WidePlate)
                    return widen(to, due, plate);

                CatchRoute.Stand? next = null;

                foreach (var stand in route.GetStands(from, time, longest_ahead * rate, plate, Catcher.BASE_DASH_SPEED))
                {
                    next = stand;
                    break;
                }

                if (next is not CatchRoute.Stand place)
                    return to;

                return type == CatchAssistType.Brake ? brake(from, to, place) : magnet(from, to, place, time, elapsed, rate, plate, hyperDashing);
            }

            private float brake(float from, float to, CatchRoute.Stand place)
            {
                if (from == to)
                    return to;

                // with the full power the catcher stops in the middle of the place, with less of it closer to its end.
                float inside = (place.Right - place.Left) / 2 * power;

                // only when it was not passed already.
                if (to > from)
                    return from <= place.Right - inside ? Math.Min(to, place.Right - inside) : to;

                return from >= place.Left + inside ? Math.Max(to, place.Left + inside) : to;
            }

            private float magnet(float from, float to, CatchRoute.Stand place, double time, double elapsed, double rate, float plate, bool hyperDashing)
            {
                int direction = Math.Sign(to - from);

                if (direction != 0)
                {
                    lastDirection = direction;
                    lastMovement = time;
                }

                float missing = place.From(from);
                int wanted = Math.Sign(missing);

                // Dense patterns are full of hyperdashes, and one touch of a key in the wrong direction would throw the catcher to the other end of the playfield.
                if (hyperDashing && place.ForMany && direction != 0 && direction != wanted)
                    to = from + direction * Math.Min(Math.Abs(to - from), (float)(Catcher.BASE_DASH_SPEED * elapsed));

                if (missing != 0)
                {
                    // the player has to go there, the magnet never does it alone.
                    if (wanted != lastDirection || Math.Abs(time - lastMovement) > magnet_memory * rate || Math.Abs(missing) > plate * 0.5f + magnet_reach * power)
                        return to;

                    // a bit faster. The way of a hyperdash is right already.
                    if (!hyperDashing)
                        to += wanted * Math.Min(Math.Max(0, place.From(to) * wanted), (float)(power * pull_speed * elapsed));
                }

                float edge = Math.Clamp(to, place.Left, place.Right);
                int outwards = Math.Sign(to - edge);

                if (outwards == 0 || (missing != 0 && outwards != wanted))
                {
                    if (direction == 0 || outwards == 0)
                        heldFor = 0;
                    return to;
                }

                // on the way out of it, before everything there is caught: only for a player who keeps the key pressed.
                heldFor += elapsed;
                return heldFor <= longest_hold * power * rate * (place.ForMany ? 1 : 0.5) ? edge : to;
            }

            private float widen(float to, ReadOnlySpan<PalpableCatchHitObject> due, float plate)
            {
                float left = float.NegativeInfinity;
                float right = float.PositiveInfinity;

                foreach (var target in due)
                {
                    if (Math.Abs(target.EffectiveX - to) > plate * (1 + power))
                        continue;

                    float newLeft = Math.Max(left, target.EffectiveX - plate * 0.98f);
                    float newRight = Math.Min(right, target.EffectiveX + plate * 0.98f);

                    if (newLeft > newRight)
                        continue;

                    left = newLeft;
                    right = newRight;
                }

                return Math.Clamp(to, left, right);
            }
        }
    }

    public enum CatchAssistType
    {
        Brake,
        Magnet,

        [Description("Wide plate")]
        WidePlate,
    }
}
