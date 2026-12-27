// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;

namespace osu.Game.Online.API.Requests.Responses
{
    /// <summary>
    /// TSG: where the player is in TSG!tilt: nowhere, in the queue or in a duel.
    /// </summary>
    public class APIDuelState
    {
        [JsonProperty(@"status")]
        public string Status = @"none";

        [JsonProperty(@"revision")]
        public long Revision;

        /// <summary>
        /// Whether tsgsama can play: "free", "busy" or "away".
        /// </summary>
        [JsonProperty(@"program")]
        public string Program = @"away";

        [JsonProperty(@"duel")]
        public APIDuel? Duel;

        public bool Waiting => Status == @"waiting";
    }

    public class APIDuel
    {
        public const int CHALLENGER = 0;
        public const int BOSS = 1;

        [JsonProperty(@"id")]
        public long ID;

        [JsonProperty(@"seat")]
        public int Seat;

        [JsonProperty(@"round")]
        public int Round;

        /// <summary>
        /// "announce", "accept", "offer", "pick", "play" or "over".
        /// </summary>
        [JsonProperty(@"phase")]
        public string Phase = string.Empty;

        [JsonProperty(@"turn")]
        public int Turn;

        [JsonProperty(@"seconds")]
        public double Seconds;

        [JsonProperty(@"players")]
        public List<Player> Players = new List<Player>();

        [JsonProperty(@"table")]
        public List<Slot> Table = new List<Slot>();

        /// <summary>
        /// Powers of the covered maps, without saying which is which.
        /// </summary>
        [JsonProperty(@"on_table")]
        public List<int> OnTable = new List<int>();

        [JsonProperty(@"rules")]
        public List<string> Rules = new List<string>();

        [JsonProperty(@"offered")]
        public List<string> Offered = new List<string>();

        /// <summary>
        /// Seconds which maps of this round have, from and to.
        /// </summary>
        [JsonProperty(@"length")]
        public List<int> Length = new List<int>();

        [JsonProperty(@"change_maps_cost")]
        public int ChangeMapsCost;

        [JsonProperty(@"change_rule_cost")]
        public int ChangeRuleCost;

        /// <summary>
        /// The map to play, or what the opponent still plays when the player is done.
        /// </summary>
        [JsonProperty(@"playing")]
        public Playing? NowPlaying;

        [JsonProperty(@"log")]
        public List<Event> Log = new List<Event>();

        [JsonProperty(@"log_count")]
        public int LogCount;

        [JsonProperty(@"winner")]
        public int? Winner;

        /// <summary>
        /// "tilt" or "left".
        /// </summary>
        [JsonProperty(@"reason")]
        public string? Reason;

        [JsonProperty(@"total")]
        public bool TotalTilt;

        /// <summary>
        /// Only for the challenger in a duel with tsgsama.
        /// </summary>
        [JsonProperty(@"story")]
        public Story? Progress;

        [JsonIgnore]
        public Player Me => Players[Seat];

        [JsonIgnore]
        public Player Opponent => Players[1 - Seat];

        [JsonIgnore]
        public bool MyTurn => Turn == Seat;

        /// <summary>
        /// Events after the first <paramref name="known"/> ones.
        /// </summary>
        public IEnumerable<Event> EventsAfter(int known) => Log.Skip(Math.Max(0, Log.Count - (LogCount - known)));

        public class Player
        {
            [JsonProperty(@"id")]
            public int ID;

            [JsonProperty(@"name")]
            public string Name = string.Empty;

            [JsonProperty(@"tilt")]
            public int Tilt;

            [JsonProperty(@"limit")]
            public int Limit;

            [JsonProperty(@"tokens")]
            public int Tokens;

            [JsonProperty(@"shaky")]
            public int Shaky;

            [JsonProperty(@"calm")]
            public int Calm;

            [JsonProperty(@"mods")]
            public List<string> Mods = new List<string>();

            [JsonProperty(@"program")]
            public bool IsProgram;

            [JsonProperty(@"level")]
            public double Level;

            [JsonProperty(@"cards_count")]
            public int CardsCount;

            [JsonProperty(@"cards")]
            public List<Card> Cards = new List<Card>();

            [JsonProperty(@"emote")]
            public Emote? LastEmote;

            [JsonIgnore]
            public float Fill => Limit <= 0 ? 1 : Math.Clamp((float)Tilt / Limit, 0, 1);
        }

        public class Card
        {
            [JsonProperty(@"card")]
            public string Name = string.Empty;

            [JsonProperty(@"level")]
            public int Level;

            [JsonProperty(@"playable")]
            public bool Playable;

            [JsonProperty(@"needs_map")]
            public bool NeedsMap;
        }

        public class Emote
        {
            [JsonProperty(@"name")]
            public string Name = string.Empty;

            [JsonProperty(@"number")]
            public long Number;
        }

        public class Slot
        {
            /// <summary>
            /// "open", "covered", "taken", "revealed" or "gone".
            /// </summary>
            [JsonProperty(@"state")]
            public string State = string.Empty;

            [JsonProperty(@"by")]
            public int? By;

            /// <summary>
            /// Null when the player should not know it.
            /// </summary>
            [JsonProperty(@"power")]
            public int? Power;

            [JsonProperty(@"hyped")]
            public double Hyped = 1;

            [JsonProperty(@"peeked")]
            public bool Peeked;

            /// <summary>
            /// What the map of the player on this place is like, null when they should not know it.
            /// </summary>
            [JsonProperty(@"map")]
            public Difficulty? Map;
        }

        public class Difficulty
        {
            [JsonProperty(@"cs")]
            public float CS;

            [JsonProperty(@"ar")]
            public float AR;

            [JsonProperty(@"od")]
            public float OD;

            public override string ToString() => $@"CS {CS:0.#}  AR {AR:0.#}  OD {OD:0.#}";
        }

        public class Playing
        {
            [JsonProperty(@"map")]
            public int Slot;

            [JsonProperty(@"seat")]
            public int Seat;

            [JsonProperty(@"power")]
            public int Power;

            /// <summary>
            /// The power with everything that makes it bigger.
            /// </summary>
            [JsonProperty(@"added")]
            public int Added;

            [JsonProperty(@"mods")]
            public List<string> Mods = new List<string>();

            /// <summary>
            /// The speed of the mod which changes it.
            /// </summary>
            [JsonProperty(@"rate")]
            public double Rate = 1;

            [JsonProperty(@"beatmap")]
            public APITrainingPlan.Map Beatmap = new APITrainingPlan.Map();

            /// <summary>
            /// Both have their maps, so it starts.
            /// </summary>
            [JsonProperty(@"go")]
            public bool Go;
        }

        public class Event
        {
            [JsonProperty(@"round")]
            public int Round;

            [JsonProperty(@"event")]
            public string Name = string.Empty;

            [JsonProperty(@"seat")]
            public int? Seat;

            [JsonProperty(@"rule")]
            public string? Rule;

            [JsonProperty(@"card")]
            public string? Card;

            [JsonProperty(@"level")]
            public int Level;

            [JsonProperty(@"map")]
            public int? Slot;

            [JsonProperty(@"power")]
            public int Power;

            [JsonProperty(@"misses")]
            public int Misses;

            [JsonProperty(@"missed")]
            public double Missed;

            [JsonProperty(@"passed")]
            public bool Passed;

            [JsonProperty(@"gained")]
            public int Gained;

            /// <summary>
            /// Who got the tilt of this map.
            /// </summary>
            [JsonProperty(@"hit")]
            public int Hit;

            [JsonProperty(@"worked")]
            public bool? Worked;

            /// <summary>
            /// What everybody took, once it is turned over.
            /// </summary>
            [JsonProperty(@"plays")]
            public List<Taken> Plays = new List<Taken>();
        }

        public class Taken
        {
            [JsonProperty(@"seat")]
            public int Seat;

            [JsonProperty(@"map")]
            public int Slot;

            [JsonProperty(@"power")]
            public int Power;

            [JsonProperty(@"beatmap")]
            public APITrainingPlan.Map Beatmap = new APITrainingPlan.Map();

            // the rest is known only after the map

            [JsonProperty(@"gained")]
            public int Gained;

            [JsonProperty(@"misses")]
            public int Misses;

            /// <summary>
            /// Null when the map was given up.
            /// </summary>
            [JsonProperty(@"accuracy")]
            public double? Accuracy;

            [JsonProperty(@"max_combo")]
            public int? MaxCombo;

            [JsonProperty(@"mods")]
            public List<string> Mods = new List<string>();
        }

        public class Story
        {
            [JsonProperty(@"level")]
            public int Level;

            [JsonProperty(@"wins")]
            public int Wins;

            [JsonProperty(@"losses")]
            public int Losses;

            [JsonProperty(@"ghosts")]
            public Dictionary<string, int> Ghosts = new Dictionary<string, int>();

            [JsonProperty(@"offered")]
            public List<string> Offered = new List<string>();
        }
    }

    /// <summary>
    /// TSG: what the player brings to a duel.
    /// </summary>
    public class APIDuelPlayer
    {
        /// <summary>
        /// Stars of a map of average power.
        /// </summary>
        [JsonProperty(@"level")]
        public double Level;

        [JsonProperty(@"story")]
        public APIDuel.Story Story = new APIDuel.Story();

        /// <summary>
        /// The points of this mode, which also decide the title.
        /// </summary>
        [JsonProperty(@"nerves")]
        public int Nerves;

        [JsonProperty(@"season")]
        public Season? CurrentSeason;

        [JsonProperty(@"wins_for_level")]
        public int WinsForLevel = 3;

        [JsonProperty(@"limits")]
        public List<int> Limits = new List<int>();

        /// <summary>
        /// Nerves, wins with tsgsama and ghosts start again in each of them.
        /// </summary>
        public class Season
        {
            [JsonProperty(@"number")]
            public int Number;

            [JsonProperty(@"ends_at")]
            public DateTimeOffset EndsAt;
        }
    }
}
