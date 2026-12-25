// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using osu.Framework.Extensions.Color4Extensions;
using osu.Game.Graphics.Containers;

namespace osu.Game.Screens.Training
{
    public partial class TrainingWaveContainer : WaveContainer
    {
        protected override bool StartHidden => true;

        public TrainingWaveContainer()
        {
            FirstWaveColour = Color4Extensions.FromHex(@"3f7cc4");
            SecondWaveColour = Color4Extensions.FromHex(@"3365a3");
            ThirdWaveColour = Color4Extensions.FromHex(@"284f80");
            FourthWaveColour = Color4Extensions.FromHex(@"1f3c61");
        }
    }
}
