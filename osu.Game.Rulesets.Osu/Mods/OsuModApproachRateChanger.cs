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
using osu.Game.Rulesets.Mods;
using osu.Game.Rulesets.Osu.Objects;
using osu.Game.Utils;

namespace osu.Game.Rulesets.Osu.Mods
{
    public class OsuModApproachRateChanger : Mod, IOverridesDifficulty, IApplicableMod
    {
        public override string Name => "AR Changer";
        public override string Acronym => "ARC";
        public override IconUsage? Icon => OsuIcon.ModTsgApproachRateChanger;
        public override ModType Type => ModType.Cheats;
        public override LocalisableString Description => "Your own approach rate on every map.";
        public override bool Ranked => true; // in rankings of its own
        public override bool ValidForMultiplayer => false;
        public override bool ValidForMultiplayerAsFreeMod => false;
        public override Type[] IncompatibleMods => new[] { typeof(OsuModAutopilot), typeof(ModAutoplay), typeof(ModDifficultyAdjust) };

        [SettingSource("AR", "The approach rate, also with Hard Rock and Easy.", 0)]
        public BindableFloat ApproachRate { get; } = new BindableFloat(9)
        {
            MinValue = 0,
            MaxValue = 12,
            Precision = 0.1f,
        };

        [SettingSource("Same at any speed", "Double Time, Half Time and Timewarp do not change how fast the circles close in.", 1)]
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
                double preempt = IBeatmapDifficultyInfo.DifficultyRange(wanted, OsuHitObject.PREEMPT_RANGE) * ModUtils.CalculateRateWithMods(mods);
                wanted = IBeatmapDifficultyInfo.InverseDifficultyRange(preempt, OsuHitObject.PREEMPT_RANGE);
            }

            difficulty.ApproachRate = (float)wanted;
        }
    }
}
