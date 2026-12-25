// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading;
using osu.Game.Beatmaps;
using osu.Game.Beatmaps.Formats;
using osu.Game.Rulesets.Mods;
using osu.Game.Rulesets.Objects;
using osu.Game.Rulesets.Objects.Types;
using osu.Game.Rulesets.Osu.Mods;
using osu.Game.Rulesets.Osu.Objects;
using osu.Game.Training;
using osuTK;

namespace osu.Game.Rulesets.Osu.Training
{
    /// <summary>
    /// How somebody hit the jumps and streams of one play. The website does the same with the replays it has
    /// (PlayMeasure and ReplayAnalyzer of Shiina), so a change here needs the same change there.
    /// </summary>
    public class OsuTrainingMeasurer : ITrainingMeasurer
    {
        /// <summary>Cursor speed between two circles, in radii per second: groups go from one number to the next.</summary>
        private static readonly int[] jump_speed = { 15, 25, 35, 45, 60 };

        private static readonly int[] stream_bpm = { 145, 165, 180, 200, 220, 300 };

        // what is summed in a group
        private const int count = 0, miss = 1, hit = 2, along = 3, along_squared = 4, side = 5, side_squared = 6, error_squared = 7, bad = 8, size = 9;

        public string? Measure(IWorkingBeatmap working, StableReplay replay, IReadOnlyList<StableReplay.Frame> frames)
        {
            var ruleset = new OsuRuleset().RulesetInfo;
            bool hardRock = (replay.Mods & 16) != 0;
            double rate = (replay.Mods & (64 | 512)) != 0 ? 1.5 : 1;

            // only Hard Rock changes the places of objects
            IBeatmap beatmap;
            using (var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(10)))
                beatmap = working.GetPlayableBeatmap(ruleset, hardRock ? new Mod[] { new OsuModHardRock() } : Array.Empty<Mod>(), timeout.Token);

            var objects = beatmap.HitObjects.Cast<OsuHitObject>().ToList();
            double radius = 54.4 - 4.48 * beatmap.Difficulty.CircleSize;
            float od = beatmap.Difficulty.OverallDifficulty;
            int window300 = (int)(80 - 6 * od), window50 = (int)(200 - 10 * od);

            var notes = objects.Where(o => o is not Spinner).ToList();
            if (notes.Count < 50 || frames.Count == 0 || radius <= 0)
                return null;

            if (working.Beatmap.BeatmapVersion < 5)
                frames = frames.Select(f => f with { Time = f.Time + LegacyBeatmapDecoder.EARLY_VERSION_TIMING_OFFSET }).ToList();

            var hits = findHits(notes, frames, radius, window50);
            int misses = 0;
            for (int i = 0; i < notes.Count; i++)
            {
                if (hits[i] == null && (notes[i] is not Slider slider || !heldAtAll(slider, frames, radius)))
                    misses++;
            }

            if (Math.Abs(misses - replay.Misses) > Math.Max(3, 0.1 * replay.Misses + 2))
                return null;

            double mean = notes.Zip(hits).Where(p => p.Second != null).Select(p => (p.Second!.Value.Time - p.First.StartTime) / rate).DefaultIfEmpty().Average();

            double[][] jumps = Enumerable.Range(0, jump_speed.Length - 1).Select(_ => new double[size]).ToArray();
            double[][] streams = Enumerable.Range(0, stream_bpm.Length - 1).Select(_ => new double[size]).ToArray();

            int run = 0;

            for (int i = 0, k = -1; i < objects.Count; i++)
            {
                var current = objects[i];

                if (current is Spinner)
                {
                    run = 0;
                    continue;
                }

                k++;
                if (i == 0) continue;

                double ms = (current.StartTime - objects[i - 1].StartTime) / rate;
                double way = Vector2.Distance(current.StackedPosition, objects[i - 1].StackedEndPosition) / radius;
                run = ms < 125 && way < 2.2 ? run + 1 : 0;
                if (ms <= 0) continue;

                double[]? group = null;

                if (current is not Slider && way >= 2.5 && ms >= 120 && ms <= 260)
                    group = find(jumps, jump_speed, way / ms * 1000);
                else if (run >= 6 && ms < 110)
                    group = find(streams, stream_bpm, 15000 / ms);

                if (group == null) continue;

                group[count]++;

                if (hits[k] is not StableReplay.Frame click)
                {
                    group[miss]++;
                    continue;
                }

                double error = (click.Time - current.StartTime) / rate;
                (double forward, double sideways) = aim(click, current.StackedPosition, k == 0 ? null : notes[k - 1].StackedEndPosition);
                forward /= radius;
                sideways /= radius;

                group[hit]++;
                group[error_squared] += (error - mean) * (error - mean);
                if (Math.Abs(error) >= window300 / rate) group[bad]++;
                group[along] += forward;
                group[along_squared] += forward * forward;
                group[side] += sideways;
                group[side_squared] += sideways * sideways;
            }

            return save(jumps.Concat(streams));
        }

        private static double[]? find(double[][] groups, int[] ends, double value)
        {
            for (int i = 0; i < groups.Length; i++)
            {
                if (value >= ends[i] && value < ends[i + 1])
                    return groups[i];
            }

            return null;
        }

        /// <summary>The press which hit every note, one note after another as in stable.</summary>
        private static StableReplay.Frame?[] findHits(List<OsuHitObject> notes, IReadOnlyList<StableReplay.Frame> frames, double radius, int window)
        {
            var hits = new StableReplay.Frame?[notes.Count];
            var clicks = new List<StableReplay.Frame>();
            int before = 0;

            foreach (var frame in frames)
            {
                int keys = frame.Keys & 0xF;
                if ((keys & ~before) != 0) clicks.Add(frame);
                before = keys;
            }

            int next = 0;

            foreach (var click in clicks.OrderBy(c => c.Time))
            {
                while (next < notes.Count && click.Time > notes[next].StartTime + window) next++;
                if (next >= notes.Count) break;
                if (click.Time < notes[next].StartTime - window) continue;

                Vector2 position = notes[next].StackedPosition;
                if (distance(click.X - position.X, click.Y - position.Y) <= radius)
                    hits[next++] = click;
            }

            return hits;
        }

        /// <summary>A slider with a missed head is a miss in stable only when nothing else of it was held.</summary>
        private static bool heldAtAll(Slider slider, IReadOnlyList<StableReplay.Frame> frames, double radius)
        {
            if (slider.Duration <= 0) return false;

            double start = slider.StartTime;
            double last = Math.Max(start + slider.Duration / 2, slider.EndTime - 36);

            var times = SliderEventGenerator.Generate(start, slider.SpanDuration, slider.Velocity, slider.TickDistance, slider.Path.Distance, slider.SpanCount())
                                            .Where(e => e.Type == SliderEventType.Tick || e.Type == SliderEventType.Repeat).Select(e => e.Time).Append(last);

            int low = 0, high = frames.Count - 1;

            while (low <= high)
            {
                int middle = (low + high) / 2;
                if (frames[middle].Time < start - 1) low = middle + 1;
                else high = middle - 1;
            }

            int f = Math.Max(0, low - 1);
            bool tracking = false;

            foreach (double time in times)
            {
                for (; f < frames.Count && frames[f].Time <= time; f++)
                {
                    Vector2 ball = slider.StackedPosition + slider.CurvePositionAt(Math.Clamp((frames[f].Time - start) / slider.Duration, 0, 1));
                    tracking = (frames[f].Keys & 0xF) != 0
                               && distance(frames[f].X - ball.X, frames[f].Y - ball.Y) <= (tracking ? radius * 2.4 : radius);
                }

                if (tracking) return true;
            }

            return false;
        }

        /// <summary>How far past the centre the press was, looking from the previous note, and how far to the side.</summary>
        private static (double, double) aim(StableReplay.Frame click, Vector2 note, Vector2? from)
        {
            if (from == null) return (0, 0);

            double x = note.X - from.Value.X, y = note.Y - from.Value.Y;
            double length = distance(x, y);
            if (length < 20) return (0, 0); // no clear direction

            x /= length;
            y /= length;
            double offX = click.X - note.X, offY = click.Y - note.Y;
            return (offX * x + offY * y, offX * -y + offY * x);
        }

        private static double distance(double x, double y) => Math.Sqrt(x * x + y * y);

        private static string save(IEnumerable<double[]> groups) => string.Join(';', groups.Select(g => g[count] == 0 ? string.Empty : string.Join(' ', g.Select(number))));

        private static string number(double value)
        {
            value = Math.Round(value * 1000) / 1000;
            return value == Math.Round(value) ? ((long)value).ToString(CultureInfo.InvariantCulture) : value.ToString("F3", CultureInfo.InvariantCulture);
        }
    }
}
