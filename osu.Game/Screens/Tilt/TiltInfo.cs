// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using System.Collections.Generic;
using osu.Framework.Extensions.Color4Extensions;
using osu.Framework.Graphics.Sprites;
using osu.Framework.Localisation;
using osu.Game.Localisation;
using osu.Game.Online.API.Requests.Responses;
using osuTK.Graphics;

namespace osu.Game.Screens.Tilt
{
    /// <summary>
    /// Names, descriptions and icons of everything in TSG!tilt. The rules themselves are on the server.
    /// </summary>
    public static class TiltInfo
    {
        public readonly record struct Entry(IconUsage Icon, LocalisableString Title, LocalisableString Description);

        public static readonly string[] BASIC_CARDS = { @"peek", @"double", @"breathe", @"hidden", @"smallcircles" };
        public static readonly string[] GHOST_CARDS = { @"coin", @"smash", @"encore", @"hype", @"warmup", @"reshuffle", @"passon" };

        /// <param name="card">The name of the card on the server.</param>
        /// <param name="level">From 1 to 3.</param>
        public static Entry Card(string card, int level)
        {
            int i = Math.Clamp(level, 1, 3) - 1;

            switch (card)
            {
                case @"peek":
                    return new Entry(FontAwesome.Solid.Eye, TsgText.Of(@"Peek"), i == 0
                        ? TsgText.Of(@"Shows you the power of one covered map.")
                        : TsgText.Of(@"Shows you the power of one covered map, and with a {0}% chance of another one too.", new[] { 0, 40, 80 }[i]));

                case @"double":
                    return new Entry(FontAwesome.Solid.Clone, TsgText.Of(@"Two at once"),
                        TsgText.Of(@"You play two maps in a row and the opponent gets what is left. With a {0}% chance the first one gives you only half of its tilt.", new[] { 10, 25, 50 }[i]));

                case @"breathe":
                    return new Entry(FontAwesome.Solid.Wind, TsgText.Of(@"Deep breath"), TsgText.Of(@"Takes away {0} tilt, but your limit falls by 3 for good.", new[] { 6, 8, 10 }[i]));

                case @"hype":
                    return new Entry(FontAwesome.Solid.Fire, TsgText.Of(@"Hype"), TsgText.Of(@"Multiplies the power of one map by {0:0.#}. Make sure that it is not you who plays it.", new[] { 2, 2.5, 3 }[i]));

                case @"encore":
                    return new Entry(FontAwesome.Solid.Bell, TsgText.Of(@"Encore"), TsgText.Of(@"With a {0}% chance the opponent has to play both maps you leave.", new[] { 50, 65, 80 }[i]));

                case @"smash":
                    return new Entry(FontAwesome.Solid.Hammer, TsgText.Of(@"Smash"), TsgText.Of(@"Breaks one map and you don't play in this round. The opponent does."));

                case @"warmup":
                    return new Entry(FontAwesome.Solid.MugHot, TsgText.Of(@"Warm hands"), TsgText.Of(@"Every map gives you {0} less tilt until the end of the duel.", level));

                case @"coin":
                    return new Entry(FontAwesome.Solid.Coins, TsgText.Of(@"Coin toss"), TsgText.Of(@"Turns one map into a breather or into a wall. Only you see which."));

                case @"passon":
                    return new Entry(FontAwesome.Solid.HandPointRight, TsgText.Of(@"Your problem"),
                        TsgText.Of(@"The tilt of your next map goes to the opponent. Works only when you are at most {0} away from your limit.", new[] { 6, 8, 10 }[i]));

                case @"reshuffle":
                    return new Entry(FontAwesome.Solid.Random, TsgText.Of(@"New hand"), TsgText.Of(@"Swaps the rest of your cards for random ones."));

                case @"hidden":
                    return new Entry(FontAwesome.Solid.EyeSlash, TsgText.Of(@"Now you see me"), TsgText.Of(@"The next map of the opponent is with Hidden."));

                case @"smallcircles":
                    return new Entry(FontAwesome.Solid.CompressArrowsAlt, TsgText.Of(@"Small circles"), TsgText.Of(@"The next map of the opponent is with Hard Rock."));

                default:
                    return new Entry(FontAwesome.Solid.Question, card, string.Empty);
            }
        }

        /// <summary>
        /// Tilt from which a card can be used at all, apart from the one which works near the limit.
        /// </summary>
        public static int CardFrom(string card) => card switch
        {
            @"hype" or @"encore" => 8,
            @"smallcircles" => 14,
            _ => 0,
        };

        public static readonly string[] RULES =
        {
            @"double", @"fast", @"breather", @"merciless", @"tax", @"chaos", @"sulk", @"lastcall", @"fog", @"shakes", @"decree", @"stronger", @"armageddon",
        };

        /// <summary>
        /// A rule with the names of those it is about, since nobody remembers at the table who is the boss.
        /// </summary>
        public static Entry Rule(string rule, APIDuel duel)
        {
            var entry = Rule(rule);
            string boss = nameOf(duel, APIDuel.BOSS), challenger = nameOf(duel, APIDuel.CHALLENGER);

            switch (rule)
            {
                case @"chaos":
                    return entry with { Description = TsgText.Of(@"{0} gets random cards in place of their own.", challenger) };

                case @"sulk":
                    return entry with { Description = TsgText.Of(@"{0} takes the easiest map off the table. No discussion.", boss) };

                case @"lastcall":
                    return entry with { Description = TsgText.Of(@"{0} loses only when 5 over the limit. Less than that and the tilt drops back below it.", boss) };

                case @"fog":
                    return entry with { Description = TsgText.Of(@"{0} needs 10 more tilt for every card.", challenger) };

                case @"shakes":
                    return entry with { Description = TsgText.Of(@"{0} loses one card, and in this round each map gives them 2 more tilt.", challenger) };

                case @"decree":
                    return entry with { Description = TsgText.Of(@"The power of the map takes tilt off {0} instead of adding it. Only their own misses add tilt.", boss) };

                case @"stronger":
                    return entry with { Description = TsgText.Of(@"{0} has to take a stronger map than {1}, or their limit falls by 4.", challenger, boss) };

                default:
                    return entry;
            }
        }

        private static string nameOf(APIDuel duel, int seat) => seat == duel.Seat ? duel.Me.Name : duel.Opponent.Name;

        public static Entry Rule(string rule)
        {
            switch (rule)
            {
                case @"double":
                    return new Entry(FontAwesome.Solid.AngleDoubleUp, TsgText.Of(@"Double"), TsgText.Of(@"The power of every map counts twice, and so do tokens."));

                case @"fast":
                    return new Entry(FontAwesome.Solid.FastForward, TsgText.Of(@"Fast forward"), TsgText.Of(@"Every map is played at 1.2x speed."));

                case @"breather":
                    return new Entry(FontAwesome.Solid.Leaf, TsgText.Of(@"Breather"), TsgText.Of(@"One of the maps is a stroll which takes tilt away. Find it."));

                case @"merciless":
                    return new Entry(FontAwesome.Solid.SkullCrossbones, TsgText.Of(@"No mercy"), TsgText.Of(@"Only maps with power 5 and more."));

                case @"tax":
                    return new Entry(FontAwesome.Solid.HandHoldingUsd, TsgText.Of(@"Card tax"), TsgText.Of(@"Every card costs a token."));

                case @"chaos":
                    return new Entry(FontAwesome.Solid.Dice, TsgText.Of(@"Shuffled cards"), TsgText.Of(@"The cards of the challenger turn into random ones."));

                case @"sulk":
                    return new Entry(FontAwesome.Solid.Angry, TsgText.Of(@"Sulking"), TsgText.Of(@"The boss takes the easiest map off the table. No discussion."));

                case @"lastcall":
                    return new Entry(FontAwesome.Solid.GlassCheers, TsgText.Of(@"Last call"), TsgText.Of(@"The boss falls only when 5 over the limit. Less than that and they pull themselves together."));

                case @"fog":
                    return new Entry(FontAwesome.Solid.Cloud, TsgText.Of(@"Brain lag"), TsgText.Of(@"The challenger needs 10 more tilt for every card."));

                case @"shakes":
                    return new Entry(FontAwesome.Solid.HandPaper, TsgText.Of(@"Shaky hands"), TsgText.Of(@"One card of the challenger is gone, and in this round each map gives them 2 more tilt."));

                case @"decree":
                    return new Entry(FontAwesome.Solid.Crown, TsgText.Of(@"I like it hard"), TsgText.Of(@"The power of a map takes tilt off the boss instead of adding it. Only the boss's own misses add tilt."));

                case @"stronger":
                    return new Entry(FontAwesome.Solid.Dumbbell, TsgText.Of(@"Coward tax"), TsgText.Of(@"When the challenger doesn't take a stronger map than the boss, their limit falls by 4."));

                case @"armageddon":
                    return new Entry(FontAwesome.Solid.Meteor, TsgText.Of(@"All or nothing"), TsgText.Of(@"Only breathers and walls."));

                default:
                    return new Entry(FontAwesome.Solid.Question, rule, string.Empty);
            }
        }

        public static LocalisableString Power(int power)
        {
            switch (power)
            {
                case <= 0: return TsgText.Of(@"breather");
                case 1: return TsgText.Of(@"stroll");
                case 2: return TsgText.Of(@"easy going");
                case 3: return TsgText.Of(@"warm-up");
                case 4: return TsgText.Of(@"normal");
                case 5: return TsgText.Of(@"strong");
                case 6: return TsgText.Of(@"spicy");
                case 7: return TsgText.Of(@"massacre");
                case 8: return TsgText.Of(@"slaughter");
                default: return TsgText.Of(@"wall");
            }
        }

        public static Color4 PowerColour(int power) => power switch
        {
            <= 0 => Color4Extensions.FromHex(@"66ccff"),
            <= 2 => Color4Extensions.FromHex(@"7ed957"),
            <= 4 => Color4Extensions.FromHex(@"ffd966"),
            <= 6 => Color4Extensions.FromHex(@"ff9f43"),
            <= 8 => Color4Extensions.FromHex(@"ff5964"),
            _ => Color4Extensions.FromHex(@"c04dff"),
        };

        /// <summary>
        /// The title for that many nerves, the same as on a profile on the website.
        /// </summary>
        public static LocalisableString NervesTitle(int nerves) => nerves switch
        {
            >= 800 => TsgText.Of(@"Boss of the table"),
            >= 500 => TsgText.Of(@"Nerves of steel"),
            >= 300 => TsgText.Of(@"Cold blood"),
            >= 150 => TsgText.Of(@"Calm"),
            >= 50 => TsgText.Of(@"Nervous"),
            _ => TsgText.Of(@"Rage quit"),
        };

        public static readonly string[] GHOSTS = { @"fullcombo", @"retry", @"afk", @"farm", @"energy", @"sniper", @"choke", @"teacher", @"sleep" };

        public static (LocalisableString Title, LocalisableString Description, Color4 Colour, IconUsage Icon) Ghost(string ghost)
        {
            switch (ghost)
            {
                case @"fullcombo":
                    return (TsgText.Of(@"Ghost of the Full Combo"), learns(@"coin"), Color4Extensions.FromHex(@"ffd966"), FontAwesome.Solid.Crown);

                case @"retry":
                    return (TsgText.Of(@"Ghost of the Retry"), learns(@"smash"), Color4Extensions.FromHex(@"ff7b7b"), FontAwesome.Solid.Redo);

                case @"afk":
                    return (TsgText.Of(@"Ghost of AFK"), learns(@"encore"), Color4Extensions.FromHex(@"9fb8d9"), FontAwesome.Solid.Bed);

                case @"farm":
                    return (TsgText.Of(@"Ghost of the Farm"), learns(@"hype"), Color4Extensions.FromHex(@"8ce99a"), FontAwesome.Solid.Seedling);

                case @"energy":
                    return (TsgText.Of(@"Ghost of the Energy Drink"), learns(@"warmup"), Color4Extensions.FromHex(@"7af0e4"), FontAwesome.Solid.Bolt);

                case @"sniper":
                    return (TsgText.Of(@"Ghost of the Sniper"), learns(@"reshuffle"), Color4Extensions.FromHex(@"c9a2ff"), FontAwesome.Solid.Crosshairs);

                case @"choke":
                    return (TsgText.Of(@"Ghost of the Choke"), learns(@"passon"), Color4Extensions.FromHex(@"ff9ccf"), FontAwesome.Solid.HeartBroken);

                case @"teacher":
                    return (TsgText.Of(@"Ghost of the Old Player"), TsgText.Of(@"Your basic cards get stronger."), Color4Extensions.FromHex(@"e8e8f0"), FontAwesome.Solid.Glasses);

                case @"sleep":
                    return (TsgText.Of(@"Ghost of Eight Hours of Sleep"), TsgText.Of(@"Your limit goes up by 2."), Color4Extensions.FromHex(@"8fa6ff"), FontAwesome.Solid.Moon);

                default:
                    return (ghost, string.Empty, Color4.White, FontAwesome.Solid.Question);
            }

            static LocalisableString learns(string card) => TsgText.Of(@"Teaches you the card ""{0}"", and next time makes it stronger.", Card(card, 1).Title);
        }

        /// <summary>
        /// What tsgsama says. She is a bit mean.
        /// </summary>
        public static readonly IReadOnlyDictionary<string, LocalisableString[]> LINES = new Dictionary<string, LocalisableString[]>
        {
            [@"hello"] = new[] { TsgText.Of(@"oh, you again. sit down"), TsgText.Of(@"you woke me up for this?"), TsgText.Of(@"i hope you warmed up") },
            [@"rule"] = new[] { TsgText.Of(@"new rule. i just made it up"), TsgText.Of(@"my table, my rules"), TsgText.Of(@"this will be funny. for me") },
            [@"weak"] = new[] { TsgText.Of(@"booring"), TsgText.Of(@"that was a map?"), TsgText.Of(@"i almost fell asleep") },
            [@"strong"] = new[] { TsgText.Of(@"NOW we are talking"), TsgText.Of(@"oh i felt that one"), TsgText.Of(@"more of these please") },
            [@"laugh"] = new[] { TsgText.Of(@"haha did you see that miss"), TsgText.Of(@"was that lag? sure it was"), TsgText.Of(@"are you ok over there") },
            [@"impressed"] = new[] { TsgText.Of(@"okay that was clean"), TsgText.Of(@"hmpf. lucky"), TsgText.Of(@"do that again, i dare you") },
            [@"tilted"] = new[] { TsgText.Of(@"i'm NOT tilted"), TsgText.Of(@"this circle was not there"), TsgText.Of(@"who mapped this") },
            [@"win"] = new[] { TsgText.Of(@"go drink some water"), TsgText.Of(@"same time tomorrow?"), TsgText.Of(@"gg ez. kidding. or not") },
            [@"lose"] = new[] { TsgText.Of(@"it was my tablet"), TsgText.Of(@"rematch. NOW"), TsgText.Of(@"i let you win") },
        };
    }
}
