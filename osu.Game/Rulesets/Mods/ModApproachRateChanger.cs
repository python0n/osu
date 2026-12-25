// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using System.Collections.Generic;
using osu.Framework.Bindables;
using osu.Framework.Graphics.Sprites;
using osu.Framework.Localisation;
using osu.Game.Beatmaps;
using osu.Game.Configuration;
using osu.Game.Graphics;
using osu.Game.Utils;

namespace osu.Game.Rulesets.Mods
{
    public abstract class ModApproachRateChanger : Mod, IOverridesDifficulty, IApplicableMod
    {
        public override string Name => "AR Changer";
        public override string Acronym => "ARC";
        public override IconUsage? Icon => OsuIcon.ModTsgApproachRateChanger;
        public override ModType Type => ModType.Cheats;
        public override LocalisableString Description => "Too fast to read?";
        public override bool Ranked => true; // in rankings of its own
        public override bool ValidForMultiplayer => false;
        public override bool ValidForMultiplayerAsFreeMod => false;
        public override Type[] IncompatibleMods => new[] { typeof(ModAutoplay), typeof(ModDifficultyAdjust) };

        /// <summary>How long before their time objects appear, for approach rates 0, 5 and 10.</summary>
        protected abstract DifficultyRange PreemptRange { get; }

        [SettingSource("AR", "The approach rate, also with Hard Rock and Easy.", 0)]
        public BindableFloat ApproachRate { get; } = new BindableFloat(9)
        {
            MinValue = 0,
            MaxValue = 12,
            Precision = 0.1f,
        };

        [SettingSource("Same at any speed", "Double Time, Half Time and Timewarp do not change how fast objects come.", 1)]
        public BindableBool KeepWithSpeed { get; } = new BindableBool(true);

        public override string ExtendedIconInformation => FormattableString.Invariant($"{ApproachRate.Value:0.#}");

        public override IEnumerable<(LocalisableString setting, LocalisableString value)> SettingDescription
        {
            get
            {
                yield return ("AR", FormattableString.Invariant($"{ApproachRate.Value:0.#}"));

                if (!KeepWithSpeed.Value)
                    yield return ("Same at any speed", "Off");
            }
        }

        public void OverrideDifficulty(BeatmapDifficulty difficulty, IReadOnlyList<Mod> mods)
        {
            double wanted = ApproachRate.Value;

            if (KeepWithSpeed.Value)
            {
                double preempt = IBeatmapDifficultyInfo.DifficultyRange(wanted, PreemptRange) * ModUtils.CalculateRateWithMods(mods);
                wanted = IBeatmapDifficultyInfo.InverseDifficultyRange(preempt, PreemptRange);
            }

            difficulty.ApproachRate = (float)wanted;
        }
    }
}
