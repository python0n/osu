// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using osu.Framework.Graphics.Sprites;
using osu.Game.Graphics;

namespace osu.Game.Rulesets.Mods
{
    /// <summary>
    /// Any key hits the right note, at the time at which the player presses it. What comes out are key presses like any others:
    /// they are in the replay and on the key counter, and the score counts like a normal one.
    /// Has nothing to do with <see cref="ModRelax"/>, which is a mod with a score multiplier and rankings of its own.
    /// </summary>
    public abstract class ModRelaxCheat : Mod, ICheatMod
    {
        public override string Name => "Relax Cheat";
        public override string Acronym => "RXC";
        public override IconUsage? Icon => OsuIcon.ModTsgRelaxCheat;
        public override ModType Type => ModType.Cheats;
        public override bool Ranked => true; // in rankings of its own
        public override bool ValidForMultiplayer => false;
        public override bool ValidForMultiplayerAsFreeMod => false;
        public override Type[] IncompatibleMods => new[] { typeof(ModRelax), typeof(ModAutoplay) };
    }
}
