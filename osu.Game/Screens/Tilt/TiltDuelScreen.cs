// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using System.Collections.Generic;
using System.Linq;
using osu.Framework.Allocation;
using osu.Framework.Bindables;
using osu.Framework.Extensions;
using osu.Framework.Extensions.Color4Extensions;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Containers;
using osu.Framework.Graphics.Shapes;
using osu.Framework.Graphics.Sprites;
using osu.Framework.Localisation;
using osu.Framework.Screens;
using osu.Framework.Threading;
using osu.Framework.Utils;
using osu.Game.Beatmaps;
using osu.Game.Database;
using osu.Game.Graphics;
using osu.Game.Graphics.Backgrounds;
using osu.Game.Graphics.Containers;
using osu.Game.Graphics.Sprites;
using osu.Game.Graphics.UserInterfaceV2;
using osu.Game.Localisation;
using osu.Game.Online.API;
using osu.Game.Online.API.Requests.Responses;
using osu.Game.Online.Spectator;
using osu.Game.Overlays;
using osu.Game.Overlays.Dialog;
using osu.Game.Overlays.Notifications;
using osu.Game.Rulesets.Mods;
using osu.Game.Screens.Play;
using osu.Game.Screens.Spectate;
using osuTK;
using osuTK.Graphics;

namespace osu.Game.Screens.Tilt
{
    /// <summary>
    /// The table of a duel. Both play at the same time, and whoever is done first can watch the other one.
    /// </summary>
    public partial class TiltDuelScreen : SpectatorScreen
    {
        public override bool DisallowExternalBeatmapRulesetChanges => true;

        [Cached]
        private readonly OverlayColourProvider colours = new OverlayColourProvider(OverlayColourScheme.Pink);

        [Resolved]
        private TiltClient client { get; set; } = null!;

        [Resolved]
        private IAPIProvider api { get; set; } = null!;

        [Resolved]
        private UserLookupCache users { get; set; } = null!;

        [Resolved]
        private BeatmapManager beatmaps { get; set; } = null!;

        [Resolved]
        private MusicController music { get; set; } = null!;

        [Resolved]
        private IDialogOverlay? dialogs { get; set; }

        [Resolved]
        private INotificationOverlay? notifications { get; set; }

        private readonly IBindable<APIDuelState> state = new Bindable<APIDuelState>();
        private readonly long duelId;

        private Container content = null!;
        private TiltEdges edges = null!;
        private TiltPlayerPanel opponent = null!;
        private TiltPlayerPanel me = null!;
        private Container<TiltMapCard> table = null!;
        private TiltMapCard[] maps = null!;
        private Container stage = null!;
        private FillFlowContainer hand = null!;
        private bool handAside;
        private FillFlowContainer buttons = null!;
        private FillFlowContainer rules = null!;
        private OsuTextFlowContainer status = null!;
        private OsuSpriteText clock = null!;
        private OsuSpriteText round = null!;
        private Container announcements = null!;
        private Container ending = null!;

        // what is on the screen now; newer states wait until everything that happened was shown
        private APIDuel shown;
        private int shownEvents;
        private bool showing;
        private double deadline;

        private const float step = 218;

        private static float place(int map) => (map - 1) * step;

        private TiltMapInfo? mapInfo;
        private int chosenCard = -1;
        private bool closed;

        public TiltDuelScreen(APIDuel duel)
            : base(duel.Opponent.ID)
        {
            duelId = duel.ID;
            shown = duel;
            // a duel which was left for a moment does not start from its first event
            shownEvents = duel.LogCount;
        }

        [BackgroundDependencyLoader]
        private void load()
        {
            maps = Enumerable.Range(0, 3).Select(i => new TiltMapCard { Anchor = Anchor.Centre, Origin = Anchor.Centre, X = place(i), Chosen = () => choose(i) }).ToArray();

            InternalChildren = new Drawable[]
            {
                new Box { RelativeSizeAxes = Axes.Both, Colour = Color4Extensions.FromHex(@"241a2b") },
                new TrianglesV2 { RelativeSizeAxes = Axes.Both, Colour = Color4Extensions.FromHex(@"6b3a68").Opacity(0.25f), Velocity = 0.3f, SpawnRatio = 0.8f, ScaleAdjust = 1.6f },
                // the bar
                new Box { RelativeSizeAxes = Axes.Both, Height = 0.36f, Anchor = Anchor.BottomLeft, Origin = Anchor.BottomLeft, Colour = Color4Extensions.FromHex(@"4a2a3f") },
                new Box { RelativeSizeAxes = Axes.X, Height = 7, RelativePositionAxes = Axes.Y, Y = 0.64f, Colour = Color4Extensions.FromHex(@"8a4c6d") },
                edges = new TiltEdges(),
                content = new Container
                    {
                        RelativeSizeAxes = Axes.Both,
                        Anchor = Anchor.Centre,
                        Origin = Anchor.Centre,
                        Children = new Drawable[]
                        {
                            opponent = new TiltPlayerPanel(158, shown.Seat == APIDuel.CHALLENGER)
                            {
                                Anchor = Anchor.TopCentre,
                                Origin = Anchor.TopCentre,
                                Y = 12,
                            },
                            me = new TiltPlayerPanel(130, shown.Seat == APIDuel.BOSS)
                            {
                                Anchor = Anchor.BottomLeft,
                                Origin = Anchor.BottomLeft,
                                Margin = new MarginPadding { Left = 26, Bottom = 66 },
                            },
                            rules = new FillFlowContainer
                            {
                                Width = 300,
                                AutoSizeAxes = Axes.Y,
                                Direction = FillDirection.Vertical,
                                Spacing = new Vector2(8),
                                Margin = new MarginPadding { Left = 26, Top = 34 },
                            },
                            new FillFlowContainer
                            {
                                Anchor = Anchor.TopRight,
                                Origin = Anchor.TopRight,
                                AutoSizeAxes = Axes.Both,
                                Direction = FillDirection.Vertical,
                                Margin = new MarginPadding { Right = 26, Top = 30 },
                                Spacing = new Vector2(6),
                                Children = new Drawable[]
                                {
                                    clock = new OsuSpriteText { Font = OsuFont.Numeric.With(size: 44), Anchor = Anchor.TopRight, Origin = Anchor.TopRight },
                                    round = new OsuSpriteText { Font = OsuFont.Default.With(size: 17, weight: FontWeight.SemiBold), Colour = colours.Content2, Anchor = Anchor.TopRight, Origin = Anchor.TopRight },
                                    new FillFlowContainer
                                    {
                                        AutoSizeAxes = Axes.Both,
                                        Direction = FillDirection.Horizontal,
                                        Spacing = new Vector2(5),
                                        Margin = new MarginPadding { Top = 10 },
                                        Anchor = Anchor.TopRight,
                                        Origin = Anchor.TopRight,
                                        ChildrenEnumerable = emotes(),
                                    },
                                }
                            },
                            new FillFlowContainer
                            {
                                Anchor = Anchor.Centre,
                                Origin = Anchor.TopCentre,
                                Y = -6,
                                AutoSizeAxes = Axes.Both,
                                Direction = FillDirection.Vertical,
                                Spacing = new Vector2(12),
                                Children = new Drawable[]
                                {
                                    new Container
                                    {
                                        Anchor = Anchor.TopCentre,
                                        Origin = Anchor.TopCentre,
                                        AutoSizeAxes = Axes.Both,
                                        Children = new Drawable[]
                                        {
                                            table = new Container<TiltMapCard>
                                            {
                                                Size = new Vector2(3 * step, TiltMapCard.SIZE.Y),
                                                Children = maps,
                                            },
                                            stage = new Container { AutoSizeAxes = Axes.Both, Anchor = Anchor.Centre, Origin = Anchor.Centre },
                                        }
                                    },
                                    status = new OsuTextFlowContainer(t => t.Font = OsuFont.Default.With(size: 18, weight: FontWeight.SemiBold))
                                    {
                                        Anchor = Anchor.TopCentre,
                                        Origin = Anchor.TopCentre,
                                        TextAnchor = Anchor.TopCentre,
                                        Width = 700,
                                        AutoSizeAxes = Axes.Y,
                                    },
                                    buttons = new FillFlowContainer
                                    {
                                        Anchor = Anchor.TopCentre,
                                        Origin = Anchor.TopCentre,
                                        AutoSizeAxes = Axes.Both,
                                        Direction = FillDirection.Horizontal,
                                        Spacing = new Vector2(10),
                                    },
                                }
                            },
                            hand = new FillFlowContainer
                            {
                                Anchor = Anchor.BottomCentre,
                                Origin = Anchor.BottomCentre,
                                AutoSizeAxes = Axes.Both,
                                Direction = FillDirection.Horizontal,
                                Spacing = new Vector2(8),
                                X = 130,
                                Margin = new MarginPadding { Bottom = 18 },
                            },
                        }
                },
                announcements = new Container { RelativeSizeAxes = Axes.Both },
                ending = new Container { RelativeSizeAxes = Axes.Both },
            };

            opponent.Avatar.Poked = () => client.Emote(@"poke");
        }

        private IEnumerable<Drawable> emotes()
        {
            yield return new osu.Game.Graphics.UserInterface.IconButton
            {
                Icon = FontAwesome.Solid.ListAlt,
                IconColour = colours.Content2,
                TooltipText = TsgText.Of(@"Results of the last round"),
                Action = toggleResults,
            };

            foreach ((string name, IconUsage icon) in new[]
                     {
                         (@"laugh", FontAwesome.Solid.LaughSquint), (@"cry", FontAwesome.Solid.SadTear), (@"rage", FontAwesome.Solid.Angry), (@"clap", FontAwesome.Solid.SignLanguage),
                     })
            {
                yield return new osu.Game.Graphics.UserInterface.IconButton
                {
                    Icon = icon,
                    IconColour = colours.Content2,
                    Action = () =>
                    {
                        me.Avatar.Emote(name);
                        client.Emote(name);
                    },
                };
            }
        }

        protected override void LoadComplete()
        {
            base.LoadComplete();

            users.GetUsersAsync(new[] { shown.Me.ID, shown.Opponent.ID }).ContinueWith(t => Schedule(() =>
            {
                var found = t.GetResultSafely();
                me.Avatar.User = found[0] ?? api.LocalUser.Value;
                if (found[1] != null) opponent.Avatar.User = found[1]!;
            }));

            show(shown);

            state.BindTo(client.State);
            state.BindValueChanged(s => arrived(s.NewValue));
            client.Refused += refused;

            if (shown.LogCount == 0)
            {
                announce(FontAwesome.Solid.Fire, @"TSG!tilt", TsgText.Of(@"{0} against {1}", shown.Players[0].Name, shown.Players[1].Name), colours.Highlight1);
                say(@"hello");
            }
        }

        private void refused(LocalisableString why) => notifications?.Post(new SimpleNotification { Text = why, Icon = FontAwesome.Solid.HandPaper });

        protected override void Update()
        {
            base.Update();

            double left = Math.Max(0, deadline - Time.Current) / 1000;
            clock.Text = shown.Phase == @"over" ? string.Empty : $@"{Math.Ceiling(left):0}";
            clock.Colour = left < 8 && shown.MyTurn ? Color4Extensions.FromHex(@"ff5964") : Color4.White;

            // the buttons need a bit of the place the cards take
            bool aside = buttons.Children.OfType<RoundedButton>().Any();

            if (aside != handAside)
            {
                handAside = aside;
                hand.MoveToY(aside ? 52 : 0, 250, Easing.OutQuint);
            }

            // the room moves a little too
            float fill = shown.Me.Fill;
            float drunk = Math.Max(0, fill - 0.6f) / 0.4f;
            content.Rotation = drunk * 0.7f * MathF.Sin((float)(Time.Current / 1300));
        }

        #region What happens

        private void arrived(APIDuelState newer)
        {
            if (newer.Duel == null || newer.Duel.ID != duelId) return;

            // a map being watched is behind by a moment, so its end can still be seen
            if (!this.IsCurrentScreen())
            {
                if (watching && (newer.Duel.Phase != @"play" || newer.Duel.MyTurn || key(newer.Duel) != watched))
                    client.RunLater(stopWatching, 3500);
                return;
            }

            catchUp();
        }

        /// <summary>
        /// Shows everything that has happened since what is on the screen, one thing after another.
        /// </summary>
        private void catchUp()
        {
            var newest = client.Duel;

            if (showing || newest == null || newest.ID != duelId || !this.IsCurrentScreen()) return;

            showing = true;
            double delay = 0;

            foreach (var happened in newest.EventsAfter(shownEvents))
            {
                Scheduler.AddDelayed(() => play(happened, newest), delay);
                delay += duration(happened);
            }

            shownEvents = newest.LogCount;

            Scheduler.AddDelayed(() =>
            {
                show(newest);
                showing = false;
                // something could have come in the meantime
                if (client.Duel?.LogCount != shownEvents || client.State.Value.Duel != newest) catchUp();
            }, delay);
        }

        private double duration(APIDuel.Event e) => e.Name switch
        {
            // what this player takes is not a surprise
            @"took" => e.Seat == shown.Seat ? 350 : 1000,
            @"reveal" => TiltReveal.DURATION,
            @"results" => TiltResults.DURATION,
            @"played" => 2300,
            @"card" => 1500,
            @"rule" or @"rule_changed" => 2300,
            @"over" => 0,
            _ => 1700,
        };

        private TiltPlayerPanel panel(int seat) => seat == shown.Seat ? me : opponent;

        private void play(APIDuel.Event e, APIDuel newest)
        {
            int seat = e.Seat ?? 0;

            switch (e.Name)
            {
                case @"rule":
                case @"rule_changed":
                    var rule = TiltInfo.Rule(e.Rule ?? string.Empty, newest);
                    announce(rule.Icon, rule.Title, rule.Description, Color4Extensions.FromHex(@"c04dff"));
                    panel(APIDuel.BOSS).Avatar.Laugh();
                    if (e.Name == @"rule") say(@"rule");
                    break;

                case @"card":
                    var card = TiltInfo.Card(e.Card ?? string.Empty, e.Level);
                    LocalisableString what = card.Description;
                    if (e.Card == @"encore") what = e.Worked == true ? TsgText.Of(@"It worked: two maps for the opponent.") : TsgText.Of(@"It did not work.");
                    announce(card.Icon, card.Title, what, Color4Extensions.FromHex(@"ff7ab8"), panel(seat));
                    panel(seat).Avatar.Poke();
                    if (e.Slot is int hit && hit < maps.Length)
                    {
                        if (e.Card == @"smash") maps[hit].TakeAway(true);
                        else maps[hit].RotateTo(5, 60).Then().RotateTo(-5, 80).Then().RotateTo(0, 60);
                    }

                    break;

                case @"took":
                    if (e.Slot is int took && took < maps.Length) take(took, seat, newest.Players[seat].Name);
                    break;

                case @"reveal":
                    status.Text = string.Empty;
                    table.FadeTo(0.12f, 250);
                    announcements.Child = new TiltReveal(newest, e) { Y = 40 };
                    break;

                case @"results":
                    status.Text = string.Empty;
                    lastResults = e;
                    showResults(newest, TiltResults.DURATION);
                    break;

                case @"again":
                    announce(FontAwesome.Solid.Redo, TsgText.Of(@"New maps"), TsgText.Of(@"There was no map like this to play. Nobody gets any tilt for it."), colours.Highlight1);
                    break;

                case @"sulk":
                    announce(FontAwesome.Solid.Angry, TiltInfo.Rule(@"sulk").Title, TsgText.Of(@"The map with power {0} is gone.", e.Power), Color4Extensions.FromHex(@"c04dff"));
                    panel(APIDuel.BOSS).Avatar.Poke();
                    break;

                case @"played":
                    showPlayed(e, newest);
                    break;

                case @"draw":
                    announce(FontAwesome.Solid.BalanceScale, TsgText.Of(@"Both over the limit"), TsgText.Of(@"It is a draw, so you play on with some of the tilt taken away."), colours.Highlight1);
                    break;

                case @"lastcall":
                    announce(FontAwesome.Solid.GlassCheers, TiltInfo.Rule(@"lastcall").Title, TsgText.Of(@"Too little over the limit. {0} is back in the game.", panel(APIDuel.BOSS) == me ? newest.Me.Name : newest.Opponent.Name), Color4Extensions.FromHex(@"c04dff"));
                    panel(APIDuel.BOSS).Avatar.Cheer();
                    break;

                case @"weaker":
                    announce(FontAwesome.Solid.Dumbbell, TiltInfo.Rule(@"stronger").Title, TsgText.Of(@"The map was not stronger. The limit of {0} falls by 4.", panel(APIDuel.BOSS) == me ? newest.Opponent.Name : newest.Me.Name), Color4Extensions.FromHex(@"c04dff"));
                    break;
            }
        }

        private APIDuel.Event? lastResults;
        private TiltResults? results;

        private void showResults(APIDuel duel, double? duration = null)
        {
            if (lastResults == null) return;

            announcements.Child = results = new TiltResults(duel, lastResults) { Y = 40 };
            if (duration == null) return;

            var shownNow = results;
            Scheduler.AddDelayed(() => shownNow.Close(), duration.Value - 200);
        }

        /// <summary>
        /// The results of the last round once more, for as long as the player wants.
        /// </summary>
        private void toggleResults()
        {
            if (showing) return;

            if (results?.IsAlive == true && results.Parent != null)
            {
                results.Close();
                results = null;
            }
            else
                showResults(shown);
        }

        /// <summary>
        /// A covered map goes from the table to the one who takes it.
        /// </summary>
        private void take(int map, int seat, string name)
        {
            bool mine = panel(seat) == me;

            maps[map].TakeAway(false);
            panel(seat).Avatar.Poke();
            status.Text = mine ? string.Empty : TsgText.Of(@"{0} takes this one", name);

            var flying = new TiltMapCard(true) { Anchor = Anchor.Centre, Origin = Anchor.Centre, Position = new Vector2(place(map), 57) };
            announcements.Child = flying;
            flying.ScaleTo(1.12f, 180, Easing.OutQuint).Delay(mine ? 0 : 300).Then()
                  .MoveTo(mine ? new Vector2(-420, 260) : new Vector2(0, -260), 420, Easing.InCubic).ScaleTo(0.35f, 420, Easing.InCubic).RotateTo(mine ? -20 : 14, 420)
                  .Then().FadeOut(80).Expire();
        }

        private void showPlayed(APIDuel.Event e, APIDuel newest)
        {
            int seat = e.Seat ?? 0;
            var player = panel(seat);
            var hit = panel(e.Hit);

            string gained = e.Gained > 0 ? $@"+{e.Gained}" : e.Gained.ToString();
            LocalisableString text = e.Hit != seat
                ? TsgText.Of(@"{0} tilt goes to {1}!", gained, newest.Players[e.Hit].Name)
                : e.Misses == 0 && e.Missed >= 1
                    ? TsgText.Of(@"{0} tilt, the map was given up", gained)
                : e.Misses == 0 && e.Passed
                    ? TsgText.Of(@"{0} tilt. Not a single miss!", gained)
                    : TsgText.Of(@"{0} tilt, misses: {1}", gained, e.Misses);

            announce(e.Passed ? FontAwesome.Solid.Check : FontAwesome.Solid.Times, newest.Players[seat].Name, text, TiltInfo.PowerColour(e.Gained), player);

            // the numbers of this one now, the rest of the table later
            hit.Show(newest.Players[e.Hit], hit == opponent);
            if (hit == me) edges.Fill = newest.Me.Fill;

            if (e.Hit != seat)
                hit.Avatar.Hurt(e.Gained);
            else if (e.Gained >= 8)
                hit.Avatar.Hurt(e.Gained);
            else if (e.Power >= 5)
                hit.Avatar.Cheer();
            else
                hit.Avatar.Sulk();

            if (newest.Players[seat].Fill > 0.7f && newest.Phase != @"over")
                player.Avatar.Eat(new TiltMapCard());

            // tsgsama talks about hers and about yours
            if (newest.Players[seat].IsProgram)
                say(e.Gained >= 12 ? @"tilted" : e.Power >= 5 ? @"strong" : e.Power <= 2 ? @"weak" : string.Empty);
            else if (e.Misses == 0 && e.Passed && e.Power >= 4)
                say(@"impressed");
            else if (e.Missed > 0.05)
                say(@"laugh");
        }

        private void say(string about)
        {
            if (!shown.Opponent.IsProgram || !TiltInfo.LINES.TryGetValue(about, out var lines)) return;

            opponent.Say(lines[RNG.Next(lines.Length)]);
        }

        private void announce(IconUsage icon, LocalisableString title, LocalisableString text, Color4 colour, TiltPlayerPanel? from = null)
        {
            var shownNow = new Container
            {
                Anchor = Anchor.Centre,
                Origin = Anchor.Centre,
                AutoSizeAxes = Axes.Both,
                Masking = true,
                CornerRadius = 18,
                BorderThickness = 3,
                BorderColour = colour,
                Children = new Drawable[]
                {
                    new Box { RelativeSizeAxes = Axes.Both, Colour = Color4Extensions.FromHex(@"1c1422").Opacity(0.96f) },
                    new FillFlowContainer
                    {
                        AutoSizeAxes = Axes.Both,
                        Direction = FillDirection.Horizontal,
                        Spacing = new Vector2(20),
                        Margin = new MarginPadding { Horizontal = 28, Vertical = 20 },
                        Children = new Drawable[]
                        {
                            new SpriteIcon { Icon = icon, Size = new Vector2(48), Colour = colour, Anchor = Anchor.CentreLeft, Origin = Anchor.CentreLeft },
                            new FillFlowContainer
                            {
                                AutoSizeAxes = Axes.Both,
                                Direction = FillDirection.Vertical,
                                Spacing = new Vector2(4),
                                Anchor = Anchor.CentreLeft,
                                Origin = Anchor.CentreLeft,
                                Children = new Drawable[]
                                {
                                    new OsuSpriteText { Text = title, Font = OsuFont.TorusAlternate.With(size: 30, weight: FontWeight.Bold) },
                                    new OsuTextFlowContainer(t => t.Font = OsuFont.Default.With(size: 17)) { AutoSizeAxes = Axes.Both, MaximumSize = new Vector2(460, float.MaxValue), Text = text },
                                }
                            },
                        }
                    },
                }
            };

            announcements.Child = shownNow;

            // flies in from the one it is about
            Vector2 start = from == null ? new Vector2(0, -260) : from == me ? new Vector2(-420, 260) : new Vector2(0, -300);
            shownNow.MoveTo(start).ScaleTo(0.3f).RotateTo(RNG.NextSingle(-14, 14)).FadeInFromZero(120)
                    .MoveTo(new Vector2(0, 40), 380, Easing.OutBack).ScaleTo(1, 380, Easing.OutBack).RotateTo(RNG.NextSingle(-2, 2), 420, Easing.OutQuint)
                    .Delay(1150).FadeOut(220).ScaleTo(0.9f, 220).Expire();
        }

        #endregion

        #region What there is to do

        private void show(APIDuel duel)
        {
            bool newTable = duel.Round != shown.Round || shown.Phase == @"offer" && duel.Phase != @"offer";
            bool shuffled = shown.Phase == @"offer" && duel.Phase == @"pick";

            shown = duel;
            chosenCard = -1;
            deadline = Time.Current + duel.Seconds * 1000;

            opponent.Show(duel.Opponent, true);
            me.Show(duel.Me, false);
            edges.Fill = duel.Me.Fill;

            round.Text = duel.Length.Count == 2
                ? TsgText.Of(@"round {0}, maps {1}", duel.Round, $@"{time(duel.Length[0])} - {time(duel.Length[1])}")
                : TsgText.Of(@"round {0}", duel.Round);

            bool playing = duel.Phase == @"play" && duel.NowPlaying != null;

            for (int i = 0; i < maps.Length; i++)
            {
                if (i < duel.Table.Count)
                    maps[i].Show(duel.Table[i], playing && duel.NowPlaying!.Slot == i ? duel.NowPlaying.Beatmap : null);
            }

            table.FadeTo(playing ? 0.12f : duel.Phase == @"announce" || duel.Phase == @"accept" ? 0.25f : 1, 250);

            if (shuffled) shuffle();
            else if (newTable && duel.Phase == @"offer")
            {
                for (int i = 0; i < maps.Length; i++)
                    maps[i].MoveToY(-60).FadeOut().Delay(i * 110).FadeIn(200).MoveToY(0, 500, Easing.OutBounce);
            }

            showRules(duel);
            showHand(duel);
            showChoices(duel);
            showMap(duel);

            if (duel.Phase == @"over" && ending.Count == 0) showEnding(duel);
        }

        private void shuffle()
        {
            for (int i = 0; i < maps.Length; i++)
            {
                // every one goes over the others and comes back, which one is which nobody can tell
                float to = place((i + 1) % 3);
                maps[i].Delay(300).MoveToX(to, 220, Easing.InOutQuad).Then().MoveToX(place((i + 2) % 3), 220, Easing.InOutQuad)
                       .Then().MoveToX(to, 180, Easing.InOutQuad).Then().MoveToX(place(i), 220, Easing.OutQuad);
                maps[i].Delay(300).ScaleTo(0.92f, 200).Delay(500).ScaleTo(1, 240, Easing.OutBack);
            }
        }

        private void showRules(APIDuel duel)
        {
            var now = duel.Phase == @"accept" || duel.Phase == @"announce" ? duel.Rules.Take(1) : duel.Rules;

            rules.Clear();

            foreach (string name in now)
            {
                var rule = TiltInfo.Rule(name, duel);
                rules.Add(new RulePanel(rule));
            }
        }

        private void showHand(APIDuel duel)
        {
            bool now = duel.Phase == @"pick" && duel.MyTurn;

            hand.Clear();
            // the new rule needs the place
            hand.FadeTo(duel.Phase == @"announce" || duel.Phase == @"accept" ? 0 : 1, 200);

            for (int i = 0; i < duel.Me.Cards.Count; i++)
            {
                int index = i;
                var card = duel.Me.Cards[i];

                hand.Add(new TiltHandCard(TiltInfo.Card(card.Name, card.Level), card.Level, now && card.Playable, Color4Extensions.FromHex(@"b0408a"))
                {
                    Used = () => useCard(index, card),
                    TooltipText = card.Playable || !now ? string.Empty : locked(duel, card.Name),
                });
            }
        }

        private static LocalisableString locked(APIDuel duel, string card)
        {
            int from = TiltInfo.CardFrom(card) + (duel.Rules.Contains(@"fog") && duel.Seat == APIDuel.CHALLENGER ? 10 : 0);

            return duel.Me.Tilt < from ? TsgText.Of(@"Works from {0} tilt.", from) : TsgText.Of(@"This card doesn't work now.");
        }

        private void useCard(int index, APIDuel.Card card)
        {
            if (!card.NeedsMap)
            {
                client.Move(@"card", index);
                return;
            }

            chosenCard = chosenCard == index ? -1 : index;

            for (int i = 0; i < hand.Count; i++)
                ((TiltHandCard)hand[i]).Chosen = i == chosenCard;

            status.Text = chosenCard < 0 ? pickText() : TsgText.Of(@"Point it at a map. Another click on the card takes it back.");
        }

        private void choose(int map)
        {
            if (chosenCard >= 0)
                client.Move(@"card", chosenCard, map);
            else
                client.Move(@"pick", map);

            foreach (var m in maps) m.Selectable = false;
        }

        private LocalisableString pickText()
        {
            string on = string.Join(@", ", shown.OnTable);

            return shown.Seat == APIDuel.CHALLENGER
                ? TsgText.Of(@"Play cards if you want, then take a map. On the table: {0}", on)
                : TsgText.Of(@"Play cards if you want, then take one of the rest. On the table there were: {0}", on);
        }

        private static string time(int seconds) => $@"{seconds / 60}:{seconds % 60:00}";

        private void showChoices(APIDuel duel)
        {
            buttons.Clear();
            string who = duel.Opponent.Name;

            for (int i = 0; i < maps.Length; i++)
                maps[i].Selectable = duel.Phase == @"pick" && duel.MyTurn && i < duel.Table.Count && duel.Table[i].State == @"covered";

            switch (duel.Phase)
            {
                case @"announce":
                    status.Text = duel.MyTurn ? TsgText.Of(@"Choose a new rule for the table") : TsgText.Of(@"{0} is making up a new rule...", who);

                    foreach (string name in duel.Offered)
                        buttons.Add(new TiltHandCard(TiltInfo.Rule(name, duel), 0, true, Color4Extensions.FromHex(@"7a35b8")) { Used = () => client.Move(@"announce", name: name) });
                    break;

                case @"accept":
                    string newest = duel.Rules.LastOrDefault() ?? string.Empty;
                    buttons.Add(new TiltHandCard(TiltInfo.Rule(newest, duel), 0, false, Color4Extensions.FromHex(@"7a35b8"), false));

                    if (duel.MyTurn)
                    {
                        status.Text = TsgText.Of(@"A new rule. You can agree or pay to have it swapped for another one.");
                        button(TsgText.Of(@"Fine"), true, () => client.Move(@"accept"));
                        button(TsgText.Of(@"Swap it ({0} tokens)", duel.ChangeRuleCost), duel.Me.Tokens >= duel.ChangeRuleCost, () => client.Move(@"change_rule"));
                    }
                    else
                        status.Text = TsgText.Of(@"{0} is thinking about your rule...", who);

                    break;

                case @"offer":
                    if (duel.MyTurn)
                    {
                        status.Text = TsgText.Of(@"These three go face down on the table. You choose first, the opponent takes one of the rest.");
                        button(TsgText.Of(@"I take these"), true, () => client.Move(@"lock_in"));
                        button(duel.ChangeMapsCost == 0 ? TsgText.Of(@"Other ones (free)") : TsgText.Of(@"Other ones (tokens: {0})", duel.ChangeMapsCost), duel.Me.Tokens >= duel.ChangeMapsCost,
                            () => client.Move(@"change_maps"));
                    }
                    else
                        status.Text = TsgText.Of(@"{0} is looking at the maps...", who);

                    break;

                case @"pick":
                    status.Text = duel.MyTurn ? pickText() : TsgText.Of(@"{0} is choosing...", who);
                    break;

                case @"play":
                    status.Text = string.Empty;
                    break;
            }

            void button(LocalisableString text, bool enabled, Action action) => buttons.Add(new RoundedButton
            {
                Text = text,
                Width = 230,
                Height = 42,
                Anchor = Anchor.CentreLeft,
                Origin = Anchor.CentreLeft,
                Enabled = { Value = enabled },
                Action = () =>
                {
                    foreach (var b in buttons.OfType<RoundedButton>()) b.Enabled.Value = false;
                    action();
                },
            });
        }

        private partial class RulePanel : CompositeDrawable
        {
            public RulePanel(TiltInfo.Entry rule)
            {
                RelativeSizeAxes = Axes.X;
                AutoSizeAxes = Axes.Y;
                Masking = true;
                CornerRadius = 10;
                InternalChildren = new Drawable[]
                {
                    new Box { RelativeSizeAxes = Axes.Both, Colour = Color4Extensions.FromHex(@"3a1f52").Opacity(0.9f) },
                    new Box { RelativeSizeAxes = Axes.Y, Width = 5, Colour = Color4Extensions.FromHex(@"c04dff") },
                    new SpriteIcon { Icon = rule.Icon, Size = new Vector2(24), Position = new Vector2(20, 14) },
                    new FillFlowContainer
                    {
                        RelativeSizeAxes = Axes.X,
                        AutoSizeAxes = Axes.Y,
                        Direction = FillDirection.Vertical,
                        Padding = new MarginPadding { Left = 58, Right = 12, Vertical = 10 },
                        Children = new Drawable[]
                        {
                            new OsuSpriteText { Text = rule.Title, Font = OsuFont.Default.With(size: 17, weight: FontWeight.Bold) },
                            new OsuTextFlowContainer(t => t.Font = OsuFont.Default.With(size: 13.5f)) { RelativeSizeAxes = Axes.X, AutoSizeAxes = Axes.Y, Text = rule.Description },
                        }
                    },
                };
            }
        }

        #endregion

        #region Playing

        private ScheduledDelegate? starting;

        // the map which was started last, and the one the opponent is watched on
        private string started = string.Empty;
        private string watched = string.Empty;

        // the map is here, and it is being counted down
        private bool ready;
        private bool counting;

        // why the map can't be played, stays on the screen until the player decides
        private LocalisableString? problem;

        private static string key(APIDuel duel) => $@"{duel.Round}/{duel.NowPlaying?.Seat}/{duel.NowPlaying?.Slot}";

        private void clearMap()
        {
            starting?.Cancel();
            mapInfo = null;
            problem = null;
            ready = counting = false;
            stage.Clear();
        }

        private void showMap(APIDuel duel)
        {
            if (duel.Phase != @"play" || duel.NowPlaying == null)
            {
                clearMap();
                return;
            }

            if (!duel.MyTurn)
            {
                showWaiting(duel);
                return;
            }

            if (problem is LocalisableString same)
            {
                offerToGiveUp(same);
                return;
            }

            if (started == key(duel))
            {
                waitForScore();
                return;
            }

            // the same map again: only the table was refreshed, or the opponent has the map now
            if (mapInfo?.Playing.Slot == duel.NowPlaying.Slot && mapInfo.Playing.Beatmap.ID == duel.NowPlaying.Beatmap.ID)
            {
                if (ready) countDown();
                return;
            }

            clearMap();
            stage.Child = mapInfo = new TiltMapInfo(duel.NowPlaying)
            {
                Ready = mapReady,
                Missing = offerToGiveUp,
            };
            mapInfo.ScaleTo(0.7f).FadeInFromZero(200).ScaleTo(1, 450, Easing.OutBack);
        }

        private void mapReady()
        {
            ready = true;

            if (shown.NowPlaying?.Go == true)
            {
                countDown();
                return;
            }

            mapInfo!.Status = TsgText.Of(@"You have the map. Waiting until {0} has theirs...", shown.Opponent.Name);
            client.Move(@"ready");
        }

        private void countDown()
        {
            if (counting || shown.NowPlaying?.Go != true) return;

            counting = true;
            count(4);

            void count(int left)
            {
                if (left == 0)
                {
                    start();
                    return;
                }

                mapInfo!.Status = TsgText.Of(@"You play in {0}...", left);
                starting = Scheduler.AddDelayed(() => count(left - 1), 1000);
            }
        }

        private void start()
        {
            if (!this.IsCurrentScreen() || shown.NowPlaying == null || !shown.MyTurn) return;

            if (mapInfo?.Local is not BeatmapInfo info) return;

            started = key(shown);

            Ruleset.Value = info.Ruleset;
            Beatmap.Value = beatmaps.GetWorkingBeatmap(info);
            Mods.Value = shown.NowPlaying.Mods.Select(m => info.Ruleset.CreateInstance().CreateModFromAcronym(m)).OfType<Mod>().ToArray();

            foreach (var mod in Mods.Value.OfType<ModRateAdjust>())
                mod.SpeedChange.Value = shown.NowPlaying.Rate;

            this.Push(new PlayerLoader(() => new TiltPlayer()));
        }

        /// <summary>
        /// The player is done and the opponent is not.
        /// </summary>
        private void showWaiting(APIDuel duel)
        {
            var map = duel.NowPlaying!.Beatmap;

            if (watched == key(duel))
            {
                // the map is being downloaded, or the first moments of the play are on their way
                if (mapInfo == null) stage.Child = mapInfo = new TiltMapInfo(duel.NowPlaying) { Ready = tryToWatch, Missing = why => mapInfo!.Status = why };
                return;
            }

            clearMap();
            status.Text = TsgText.Of(@"You are done. {0} is still playing: {1}", duel.Opponent.Name, $@"{map.Artist} - {map.Title} ({time(map.Length)})");

            // how tsgsama did is known as soon as the player is done
            if (duel.Opponent.IsProgram) return;

            buttons.Child = new RoundedButton
            {
                Text = TsgText.Of(@"Watch"),
                Width = 230,
                Height = 42,
                Action = () =>
                {
                    watched = key(duel);
                    buttons.Clear();
                    status.Text = string.Empty;
                    showWaiting(duel);
                },
            };
        }

        private void waitForScore()
        {
            clearMap();
            status.Text = TsgText.Of(@"Waiting for your score...");
            starting = Scheduler.AddDelayed(() => offerToGiveUp(TsgText.Of(@"Your score did not arrive. When you did not hit a single note, there is none.")), 9000);
        }

        private void offerToGiveUp(LocalisableString why)
        {
            starting?.Cancel();
            problem = why;
            status.Text = why;
            buttons.Clear();
            buttons.Add(new RoundedButton
            {
                Text = TsgText.Of(@"Play it again"),
                Width = 230,
                Height = 42,
                Action = () =>
                {
                    started = string.Empty;
                    clearMap();
                    buttons.Clear();
                    status.Text = string.Empty;
                    showMap(shown);
                },
            });
            buttons.Add(new RoundedButton
            {
                Text = TsgText.Of(@"Give this map up"),
                Width = 230,
                Height = 42,
                Action = () =>
                {
                    buttons.Clear();
                    client.Move(@"give_up");
                },
            });
        }

        #endregion

        #region Watching

        private bool watching;

        protected override void OnNewPlayingUserState(int userId, SpectatorState spectatorState)
        {
        }

        private SpectatorGameplayState? theirs;

        protected override void StartGameplay(int userId, SpectatorGameplayState gameplay) => Schedule(() =>
        {
            theirs = gameplay;
            tryToWatch();
        });

        private void tryToWatch()
        {
            var duel = client.Duel;

            if (duel?.NowPlaying == null || duel.MyTurn || key(duel) != watched || !this.IsCurrentScreen()) return;

            if (theirs == null || theirs.Score.ScoreInfo.BeatmapInfo!.OnlineID != duel.NowPlaying.Beatmap.ID)
            {
                if (mapInfo != null) mapInfo.Status = TsgText.Of(@"In a moment you will watch {0}.", duel.Opponent.Name);
                return;
            }

            var gameplay = theirs;
            watching = true;
            Beatmap.Value = gameplay.Beatmap;
            Ruleset.Value = gameplay.Ruleset.RulesetInfo;
            this.Push(new SpectatorPlayerLoader(gameplay.Score, () => new SoloSpectatorPlayer(gameplay.Score)));
        }

        private void stopWatching()
        {
            if (watching && !this.IsCurrentScreen()) this.MakeCurrent();
        }

        protected override void FailGameplay(int userId)
        {
            if (this.GetChildScreen() is SpectatorPlayerLoader loader && loader.GetChildScreen() is SoloSpectatorPlayer player)
                player.AllowFail();
        }

        protected override void QuitGameplay(int userId)
        {
            theirs = null;
            stopWatching();
        }

        #endregion

        #region The end

        private void showEnding(APIDuel duel)
        {
            bool won = duel.Winner == duel.Seat;
            var loser = won ? opponent : me;

            if (duel.Reason == @"tilt") loser.Avatar.Explode();
            else loser.Avatar.Sulk();

            (won ? me : opponent).Avatar.Hearts(8);
            say(won ? @"lose" : @"win");

            ending.Add(new TiltEnding(duel, close) { Alpha = 0 });
            ending[0].Delay(duel.Reason == @"tilt" ? 2900 : 900).FadeIn(400);
        }

        private void close()
        {
            if (this.IsCurrentScreen()) this.Exit();
        }

        #endregion

        public override void OnEntering(ScreenTransitionEvent e)
        {
            base.OnEntering(e);
            this.FadeInFromZero(400, Easing.OutQuint);
            music.EnsurePlayingSomething();
        }

        public override void OnSuspending(ScreenTransitionEvent e)
        {
            starting?.Cancel();
            this.FadeOut(250);
            base.OnSuspending(e);
        }

        public override void OnResuming(ScreenTransitionEvent e)
        {
            base.OnResuming(e);

            watching = false;
            this.FadeIn(300);
            Mods.Value = Array.Empty<Mod>();
            music.EnsurePlayingSomething();

            // whoever has seen enough goes back to waiting
            watched = string.Empty;
            clearMap();
            showChoices(shown);
            showMap(shown);

            client.Refresh();
            catchUp();
        }

        public override bool OnExiting(ScreenExitEvent e)
        {
            if (!closed && client.Duel is APIDuel duel && duel.ID == duelId && duel.Phase != @"over")
            {
                dialogs?.Push(new ConfirmDialog(TsgText.Of(@"When you leave the table, you lose this duel."), () =>
                {
                    closed = true;
                    client.Abandon();
                    if (this.IsCurrentScreen()) this.Exit();
                }));

                if (dialogs != null) return true;
            }

            client.Refused -= refused;
            this.FadeOut(300);
            return base.OnExiting(e);
        }

        protected override void Dispose(bool isDisposing)
        {
            base.Dispose(isDisposing);

            if (client != null) client.Refused -= refused;
        }
    }
}
