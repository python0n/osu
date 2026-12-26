// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using osu.Framework.Allocation;
using osu.Framework.Bindables;
using osu.Framework.Graphics;
using osu.Framework.Threading;
using osu.Game.Localisation;
using osu.Game.Online.API;
using osu.Game.Online.API.Requests;
using osu.Game.Online.API.Requests.Responses;
using osu.Framework.Localisation;

namespace osu.Game.Screens.Tilt
{
    /// <summary>
    /// Keeps the duel of the player up to date and sends their moves. Lives outside of the screens,
    /// because those stop updating while a map is played or watched on top of them.
    /// </summary>
    public partial class TiltClient : Component
    {
        public IBindable<APIDuelState> State => state;

        /// <summary>
        /// A move was refused, with a text for the player.
        /// </summary>
        public event Action<LocalisableString>? Refused;

        private readonly Bindable<APIDuelState> state = new Bindable<APIDuelState>(new APIDuelState());

        [Resolved]
        private IAPIProvider api { get; set; } = null!;

        private GetDuelRequest? asking;
        private ScheduledDelegate? askAgain;

        // the server may not know yet that the player left it
        private long? abandoned;

        // answers to questions from before a move are out of date
        private int moves;

        public APIDuel? Duel => state.Value.Duel;

        /// <summary>
        /// Asks where the player is, and keeps asking as long as they wait or play.
        /// </summary>
        public void Refresh()
        {
            moves++;
            asking = null;
            ask(0);
        }

        public void Join(bool withProgram) => send(new JoinDuelRequest(withProgram));

        public void Leave()
        {
            moves++;
            asking = null;
            askAgain?.Cancel();
            state.Value = new APIDuelState { Program = state.Value.Program };
            api.Queue(new LeaveDuelRequest());
        }

        /// <summary>
        /// Leaves the table in the middle of a duel, which loses it.
        /// </summary>
        public void Abandon()
        {
            abandoned = Duel?.ID;
            Leave();
            api.Queue(new DuelMoveRequest(@"leave"));
        }

        public void Move(string action, int index = 0, int? mapIndex = null, string name = "") => send(new DuelMoveRequest(action, index, mapIndex, name));

        public void Emote(string name) => api.Queue(new DuelEmoteRequest(name));

        /// <summary>
        /// For screens which are not updated because something is on top of them.
        /// </summary>
        public void RunLater(Action action, double delay) => Schedule(() => Scheduler.AddDelayed(action, delay));

        private void send(APIRequest<APIDuelState> request)
        {
            int move = ++moves;
            asking = null;

            request.Success += answer =>
            {
                if (move == moves) accept(answer);
            };
            request.Failure += e =>
            {
                if (move != moves) return;

                Refused?.Invoke(explain(e.Message));
                ask(0);
            };
            api.Queue(request);
        }

        private void ask(long known)
        {
            askAgain?.Cancel();

            int move = moves;
            var request = asking = new GetDuelRequest(known);

            request.Success += answer =>
            {
                if (move == moves && asking == request) accept(answer);
            };
            request.Failure += _ =>
            {
                if (move == moves && asking == request) askAgain = Scheduler.AddDelayed(() => ask(0), 3000);
            };
            api.PerformAsync(request);
        }

        private void accept(APIDuelState answer)
        {
            if (answer.Duel != null && answer.Duel.ID == abandoned)
                answer = new APIDuelState { Program = answer.Program };

            var before = state.Value;
            bool old = answer.Duel != null && answer.Duel.ID == before.Duel?.ID && answer.Revision <= before.Revision;

            if (!old)
                state.Value = answer;

            if (state.Value.Duel != null)
                ask(state.Value.Revision);
            else if (state.Value.Waiting)
                ask(1);
        }

        private static LocalisableString explain(string reason)
        {
            // the server answers with the name of the reason
            if (reason.Contains(@"program_busy")) return TsgText.Of(@"tsgsama is playing with somebody else right now.");
            if (reason.Contains(@"program_away")) return TsgText.Of(@"tsgsama is not here right now.");
            if (reason.Contains(@"no_tokens")) return TsgText.Of(@"You don't have enough tokens.");
            if (reason.Contains(@"card_locked")) return TsgText.Of(@"This card doesn't work now.");
            if (reason.Contains(@"not_now") || reason.Contains(@"no_target") || reason.Contains(@"no_card") || reason.Contains(@"not_offered")) return TsgText.Of(@"You can't do that now.");

            return TsgText.Of(@"TSG did not answer. Try again.");
        }

        protected override void Dispose(bool isDisposing)
        {
            base.Dispose(isDisposing);
            asking = null;
            moves++;
        }
    }
}
