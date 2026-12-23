// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using osu.Framework.Graphics.Sprites;
using osu.Framework.Localisation;
using osu.Game.Graphics;
using osu.Game.Rulesets.Mods;

namespace osu.Game.Rulesets.Osu.Mods
{
    public class OsuModFlashlightRemover : Mod, IRemovesMod, IApplicableMod
    {
        public override string Name => "Flashlight Remover";
        public override string Acronym => "FLR";
        public override IconUsage? Icon => OsuIcon.ModTsgFlashlightRemover;
        public override ModType Type => ModType.Cheats;
        public override LocalisableString Description => "Flashlight counts, but you see it all.";
        public override bool Ranked => true; // in rankings of its own
        public override bool ValidForMultiplayer => false;
        public override bool ValidForMultiplayerAsFreeMod => false;
        public override Type[] IncompatibleMods => new[] { typeof(OsuModAutopilot), typeof(ModAutoplay) };

        public bool Removes(Mod mod) => mod is ModFlashlight;
    }
}
