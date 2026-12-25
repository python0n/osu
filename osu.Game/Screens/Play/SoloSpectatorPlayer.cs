// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System.Linq;
using osu.Framework.Allocation;
using osu.Framework.Extensions.ObjectExtensions;
using osu.Framework.Screens;
using osu.Game.Beatmaps;
using osu.Game.Online.Spectator;
using osu.Game.Scoring;
using osu.Game.Screens.Play.Leaderboards;
using osu.Game.Screens.Ranking;
using osu.Game.Users;

namespace osu.Game.Screens.Play
{
    public partial class SoloSpectatorPlayer : SpectatorPlayer
    {
        private readonly Score score;

        [Cached(typeof(IGameplayLeaderboardProvider))]
        private SoloGameplayLeaderboardProvider leaderboardProvider = new SoloGameplayLeaderboardProvider();

        protected override bool CountStableScore => true;

        protected override UserActivity InitialActivity => new UserActivity.SpectatingUser(Score.ScoreInfo);

        public SoloSpectatorPlayer(Score score)
            : base(score, new PlayerConfiguration
            {
                AllowUserInteraction = false,
                ShowLeaderboard = true,
                AllowRestart = false
            })
        {
            this.score = score;
        }

        protected override ResultsScreen CreateResults(ScoreInfo score)
        {
            if (ScoreProcessor.StableScore != null)
            {
                score.TotalScore = ScoreProcessor.StableScore.TotalScore.Value;
                score.Accuracy = ScoreProcessor.StableScore.Accuracy.Value;
                if (score.Rank != ScoreRank.F)
                    score.Rank = ScoreProcessor.StableScore.Rank.Value;
            }

            return base.CreateResults(score);
        }

        [BackgroundDependencyLoader]
        private void load()
        {
            SpectatorClient.OnUserBeganPlaying += userBeganPlaying;
            SpectatorClient.OnUserFinishedPlaying += userFinishedPlaying;

            AddInternal(leaderboardProvider);
        }

        public override bool OnExiting(ScreenExitEvent e)
        {
            SpectatorClient.OnUserBeganPlaying -= userBeganPlaying;
            SpectatorClient.OnUserFinishedPlaying -= userFinishedPlaying;

            return base.OnExiting(e);
        }

        private void userBeganPlaying(int userId, SpectatorState state)
        {
            if (userId != score.ScoreInfo.UserID) return;

            Schedule(() =>
            {
                if (this.IsCurrentScreen()) this.Exit();
            });
        }

        private bool passed;

        private void userFinishedPlaying(int userId, SpectatorState state)
        {
            if (userId == score.ScoreInfo.UserID && state.State == SpectatedUserState.Passed)
                passed = true;
        }

        protected override void Update()
        {
            base.Update();

            // a play from stable does not say how much of the map was judged before the first frame which arrived here.
            if (passed && LoadedBeatmapSuccessfully && score.Replay.Frames.LastOrDefault(f => f.Header != null)?.Header?.FromStable == true
                && !ScoreProcessor.HasCompleted.Value && GameplayClockContainer.CurrentTime > GameplayState.Beatmap.GetLastObjectTime() + 1000)
            {
                passed = false;
                ScoreProcessor.SkipRemaining();
            }
        }

        #region Fail handling

        protected override bool CheckModsAllowFailure()
        {
            if (!allowFail)
                return false;

            return base.CheckModsAllowFailure();
        }

        private bool allowFail;

        /// <summary>
        /// Should be called when it is apparent that the player being spectated has failed.
        /// This will subsequently stop blocking the fail screen from displaying (usually done out of safety).
        /// </summary>
        public void AllowFail() => allowFail = true;

        #endregion

        protected override void Dispose(bool isDisposing)
        {
            base.Dispose(isDisposing);

            if (SpectatorClient.IsNotNull())
            {
                SpectatorClient.OnUserBeganPlaying -= userBeganPlaying;
                SpectatorClient.OnUserFinishedPlaying -= userFinishedPlaying;
            }
        }
    }
}
