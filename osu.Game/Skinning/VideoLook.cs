// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using Newtonsoft.Json;
using osu.Framework.Audio;
using osu.Game.Configuration;
using osu.Game.Database;
using osu.Game.Extensions;
using osu.Game.IO;

namespace osu.Game.Skinning
{
    /// <summary>
    /// TSG: how the game of the player looks and sounds, for videos of replays which the server records.
    /// They are recorded by another program, so this is only what it knows too. Null is left as it is set on the website.
    /// </summary>
    public class VideoLook
    {
        [JsonProperty(@"skin")]
        public string Skin = string.Empty;

        /// <summary>Whether there is a skin to send. The built-in ones are not made of files, and their copies with another layout have no images.</summary>
        [JsonProperty(@"has_skin")]
        public bool HasSkin;

        [JsonProperty(@"dim")]
        public double? Dim;

        [JsonProperty(@"lighten_breaks")]
        public bool? LightenBreaks;

        [JsonProperty(@"music_volume")]
        public double? MusicVolume;

        [JsonProperty(@"hitsound_volume")]
        public double? HitsoundVolume;

        [JsonProperty(@"cursor_size")]
        public double? CursorSize;

        [JsonProperty(@"cursor_scale_cs")]
        public bool? CursorScaleCircleSize;

        [JsonProperty(@"cursor_ripples")]
        public bool? CursorRipples;

        [JsonProperty(@"storyboard")]
        public bool? Storyboard;

        [JsonProperty(@"beatmap_colours")]
        public bool? BeatmapColours;

        [JsonProperty(@"beatmap_hitsounds")]
        public bool? BeatmapHitsounds;

        [JsonProperty(@"hit_lighting")]
        public bool? HitLighting;

        [JsonProperty(@"snaking_in")]
        public bool? SnakingIn;

        [JsonProperty(@"snaking_out")]
        public bool? SnakingOut;

        [JsonProperty(@"borders")]
        public bool? Borders;

        [JsonProperty(@"leaderboard")]
        public bool? Leaderboard;

        [JsonProperty(@"key_overlay")]
        public bool? KeyOverlay;

        [JsonProperty(@"pp_counter")]
        public bool? PerformancePoints;

        [JsonProperty(@"unstable_rate")]
        public bool? UnstableRate;

        [JsonProperty(@"hit_error_meter")]
        public bool? HitErrorMeter;

        [JsonProperty(@"aim_error_meter")]
        public bool? AimErrorMeter;

        [JsonProperty(@"hit_counter")]
        public bool? HitCounter;

        [JsonProperty(@"scroll_speed")]
        public double? ScrollSpeed;

        [JsonProperty(@"scroll_up")]
        public bool? ScrollUp;

        public static VideoLook Of(Skin skin, OsuConfigManager config, AudioManager audio, RealmAccess realm)
        {
            // settings of rulesets are not known here by their names, only by what is in the database
            var osu = settingsOf(@"osu");
            var mania = settingsOf(@"mania");

            var look = new VideoLook
            {
                Skin = skin.SkinInfo.PerformRead(s => s.Name),
                HasSkin = skin.SkinInfo.PerformRead(s => !s.Protected && s.Files.ToArray().Any(f => IsUsed(f.Filename) && f.Filename.EndsWith(@".png", StringComparison.OrdinalIgnoreCase))),
                Dim = config.Get<double>(OsuSetting.DimLevel),
                LightenBreaks = config.Get<bool>(OsuSetting.LightenDuringBreaks),
                MusicVolume = audio.VolumeTrack.Value,
                HitsoundVolume = audio.VolumeSample.Value * config.Get<double>(OsuSetting.HitsoundVolume),
                CursorSize = config.Get<float>(OsuSetting.GameplayCursorSize),
                CursorScaleCircleSize = config.Get<bool>(OsuSetting.AutoCursorSize),
                Storyboard = config.Get<bool>(OsuSetting.ShowStoryboard),
                BeatmapColours = config.Get<bool>(OsuSetting.BeatmapColours),
                BeatmapHitsounds = config.Get<bool>(OsuSetting.BeatmapHitsounds),
                HitLighting = config.Get<bool>(OsuSetting.HitLighting),
                Leaderboard = config.Get<bool>(OsuSetting.GameplayLeaderboard),
                KeyOverlay = config.Get<bool>(OsuSetting.KeyOverlay),
                SnakingIn = flag(@"SnakingInSliders"),
                SnakingOut = flag(@"SnakingOutSliders"),
                CursorRipples = flag(@"ShowCursorRipples"),
                Borders = osu.TryGetValue(@"PlayfieldBorderStyle", out string? border) ? border != @"None" && border != @"0" : null,
                ScrollSpeed = mania.TryGetValue(@"ScrollSpeed", out string? speed) && double.TryParse(speed, NumberStyles.Float, CultureInfo.InvariantCulture, out double scroll) ? scroll : null,
                ScrollUp = mania.TryGetValue(@"ScrollDirection", out string? direction) ? direction == @"Up" || direction == @"0" : null,
            };

            look.readLayout(skin);
            return look;

            Dictionary<string, string> settingsOf(string ruleset) => realm.Run(r => r.All<RealmRulesetSetting>().Where(s => s.RulesetName == ruleset).ToArray().Where(s => s.Variant == 0)
                                                                                    .GroupBy(s => s.Key).ToDictionary(s => s.Key, s => s.Last().Value));

            bool? flag(string key) => osu.TryGetValue(key, out string? value) && bool.TryParse(value, out bool on) ? on : null;
        }

        /// <summary>
        /// Which counters the player has on the screen. Only for skins with a layout of their own.
        /// </summary>
        private void readLayout(Skin skin)
        {
            if (!skin.LayoutInfos.TryGetValue(GlobalSkinnableContainers.MainHUDComponents, out var layout))
                return;

            string[] components = layout.AllDrawables.SelectMany(withChildren).Select(d => d.Type.Name).ToArray();

            if (components.Length == 0)
                return;

            PerformancePoints = any(@"PerformancePointsCounter");
            UnstableRate = any(@"UnstableRateCounter");
            HitErrorMeter = any(@"BarHitErrorMeter") || any(@"ColourHitErrorMeter");
            AimErrorMeter = any(@"AimErrorMeter");
            HitCounter = any(@"JudgementCounterDisplay");

            bool any(string name) => components.Any(c => c.EndsWith(name, StringComparison.Ordinal));
        }

        private static IEnumerable<SerialisedDrawableInfo> withChildren(SerialisedDrawableInfo info) => info.Children.SelectMany(withChildren).Prepend(info);

        private static readonly string[] extensions = { @".png", @".jpg", @".jpeg", @".wav", @".mp3", @".ogg", @".ini" };

        /// <summary>What a video of osu! never shows, and what makes most skins big.</summary>
        private static readonly string[] unused =
        {
            @"taiko", @"fruit-", @"mania", @"pippidon", @"menu-", @"comboburst", @"button-", @"welcome", @"seeya", @"heartbeat", @"pause-", @"fail-", @"options-", @"rank-forum",
            @"match-", @"multi-", @"key-", @"shutter", @"back-button", @"check-", @"click-", @"select-", @"metronomelow", @"nightcore-", @"star2", @"songselect",
        };

        internal static bool IsUsed(string filename)
        {
            string name = filename.Replace('\\', '/');
            string own = name[(name.LastIndexOf('/') + 1)..];
            return extensions.Contains(Path.GetExtension(own).ToLowerInvariant()) && !unused.Any(u => own.StartsWith(u, StringComparison.OrdinalIgnoreCase));
        }

        /// <summary>
        /// The skin as an .osk file with only what can be used. Takes a while, not for the update thread.
        /// </summary>
        public static byte[] Pack(Skin skin, IStorageResourceProvider resources)
        {
            var files = skin.SkinInfo.PerformRead(s => s.Files.Select(f => (f.Filename, Path: f.File.GetStoragePath())).ToArray());

            using (var output = new MemoryStream())
            {
                using (var archive = new ZipArchive(output, ZipArchiveMode.Create, true))
                {
                    foreach (var (filename, path) in files.Where(f => IsUsed(f.Filename)).DistinctBy(f => f.Filename.ToLower(CultureInfo.InvariantCulture)))
                    {
                        byte[]? content = resources.Files.Get(path);
                        if (content == null) continue;

                        using (var entry = archive.CreateEntry(filename, CompressionLevel.Fastest).Open())
                            entry.Write(content);
                    }
                }

                return output.ToArray();
            }
        }
    }
}
