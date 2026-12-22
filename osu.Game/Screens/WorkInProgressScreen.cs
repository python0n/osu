// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using osu.Game.Screens.Backgrounds;

namespace osu.Game.Screens
{
    /// <summary>
    /// TSG: shown instead of a part of the game the server does not have yet.
    /// </summary>
    public partial class WorkInProgressScreen : OsuScreen
    {
        protected override BackgroundScreen CreateBackground() => new BackgroundScreenDefault();

        public WorkInProgressScreen(string name)
        {
            InternalChild = new ScreenWhiteBox.UnderConstructionMessage(name, "Work in progress");
        }
    }
}
