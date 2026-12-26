// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using osu.Framework.Screens;
using osu.Game.Scoring;
using osu.Game.Screens.Play;
using osu.Game.Screens.Ranking;

namespace osu.Game.Screens.Tilt
{
    /// <summary>
    /// A map of a duel: an ordinary play which counts everywhere, only it can't be paused or repeated,
    /// and running out of health does not end it.
    /// </summary>
    public partial class TiltPlayer : SoloPlayer
    {
        public TiltPlayer()
            : base(new PlayerConfiguration
            {
                AllowPause = false,
                AllowRestart = false,
            })
        {
        }

        protected override void PerformFail()
        {
            // as in multiplayer, only the rank is lost
            ScoreProcessor.FailScore(Score.ScoreInfo);
        }

        protected override ResultsScreen CreateResults(ScoreInfo score) => new TiltResultsScreen(score);
    }

    /// <summary>
    /// The result for a moment, and back to the table.
    /// </summary>
    public partial class TiltResultsScreen : SoloResultsScreen
    {
        public const double STAYS = 4500;

        public TiltResultsScreen(ScoreInfo score)
            : base(score)
        {
            AllowRetry = false;
        }

        protected override void LoadComplete()
        {
            base.LoadComplete();

            Scheduler.AddDelayed(() =>
            {
                if (this.IsCurrentScreen()) this.Exit();
            }, STAYS);
        }
    }
}
