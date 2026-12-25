// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using System.Collections.Generic;
using System.Linq;
using osu.Framework.Bindables;
using osu.Framework.Localisation;
using osu.Game.Configuration;
using osu.Game.Rulesets.Mania.Objects;
using osu.Game.Rulesets.Mania.Objects.Drawables;
using osu.Game.Rulesets.Mania.UI;
using osu.Game.Rulesets.Mods;
using osu.Game.Rulesets.Objects.Drawables;
using osu.Game.Rulesets.Scoring;
using osu.Game.Rulesets.UI;
using osu.Game.Screens.Play;

namespace osu.Game.Rulesets.Mania.Mods
{
    /// <summary>
    /// Any key hits the nearest note, whichever column it is in. Hold notes stay held as long as any key is down.
    /// </summary>
    public class ManiaModRelaxCheat : ModRelaxCheat, IUpdatableByPlayfield, IApplicableToDrawableRuleset<ManiaHitObject>, IApplicableToPlayer, IInputTranslator<ManiaAction>
    {
        public override LocalisableString Description => "Every key is the right one.";

        [SettingSource("Whole chords", "One key hits all notes of a chord. When off, every note needs a press of its own.")]
        public BindableBool WholeChords { get; } = new BindableBool();

        public override IEnumerable<(LocalisableString setting, LocalisableString value)> SettingDescription
        {
            get { yield return ("Whole chords", WholeChords.Value ? "On" : "Off"); }
        }

        /// <summary>How long a key is held for a note, in real time.</summary>
        private const double hold_time = 40;

        /// <summary>Notes closer than this are a chord. Some maps have them a millisecond apart.</summary>
        private const double chord_gap = 2;

        private ManiaInputManager inputManager = null!;
        private ManiaPlayfield playfield = null!;

        /// <summary>Pressed columns and when to let them go: after a while, or at the end of a hold note.</summary>
        private readonly Dictionary<ManiaAction, (double time, bool holdNote)> held = new Dictionary<ManiaAction, (double, bool)>();

        /// <summary>How many keys the player holds.</summary>
        private int keysDown;

        /// <summary>Presses of the player which could not be used right away, because the column was still down.</summary>
        private readonly Queue<ManiaAction> repeats = new Queue<ManiaAction>();

        public void ApplyToDrawableRuleset(DrawableRuleset<ManiaHitObject> drawableRuleset)
        {
            var maniaRuleset = (DrawableManiaRuleset)drawableRuleset;
            inputManager = maniaRuleset.KeyBindingInputManager;
            playfield = maniaRuleset.Playfield;
        }

        public void ApplyToPlayer(Player player)
        {
            // a replay already has the right keys in it.
            if (inputManager.ReplayInputHandler == null)
                inputManager.InputTranslator = this;
        }

        public void OnKeyPressed(ManiaAction key)
        {
            keysDown++;
            press(key);
        }

        public void OnKeyReleased(ManiaAction key)
        {
            keysDown = Math.Max(0, keysDown - 1);

            if (keysDown > 0)
                return;

            foreach (var column in held.Where(h => h.Value.holdNote).Select(h => h.Key).ToArray())
                release(column);
        }

        public void Update(Playfield _)
        {
            double time = playfield.Time.Current;

            foreach (var column in held.Where(h => time >= h.Value.time).Select(h => h.Key).ToArray())
                release(column);

            for (int i = repeats.Count; i > 0; i--)
                press(repeats.Dequeue());
        }

        private void press(ManiaAction key)
        {
            double time = playfield.Time.Current;
            var notes = new List<(Column column, DrawableHitObject note, double start)>();
            bool closeToOwnColumn = false;

            foreach (var column in playfield.Stages.SelectMany(s => s.Columns))
            {
                if (nextNote(column, time) is not DrawableHitObject note)
                    continue;

                double offset = time - note.HitObject.StartTime;
                var result = windowsOf(note).ResultFor(offset);

                // spamming should not end in the worst possible hits.
                if (result.IsHit() && (offset >= 0 || result > HitResult.Meh))
                    notes.Add((column, note, note.HitObject.StartTime));
                else if (result != HitResult.None && column.Action.Value == key)
                    closeToOwnColumn = true;
            }

            if (notes.Count == 0)
            {
                // a hold note which was let go, or the head of which was missed.
                var dropped = playfield.Stages.SelectMany(s => s.Columns).FirstOrDefault(c => !held.ContainsKey(c.Action.Value) && c.HitObjectContainer.AliveObjects.OfType<DrawableHoldNote>()
                    .Any(h => h.Head.Judged && !h.Tail.Judged && time < h.HitObject.EndTime));

                if (dropped != null)
                    hold(dropped, dropped.HitObjectContainer.AliveObjects.OfType<DrawableHoldNote>().First(h => h.Head.Judged && !h.Tail.Judged));
                else if (!closeToOwnColumn && !held.ContainsKey(key))
                    pressColumn(key, time + hold_time * playfield.Clock.Rate, false); // hits nothing, but looks and sounds like a key

                return;
            }

            // the nearest one, so that a note which was left out does not move all those after it.
            double nearest = notes.MinBy(n => (Math.Abs(time - n.start), n.start)).start;
            var chord = notes.Where(n => Math.Abs(n.start - nearest) <= chord_gap).ToArray();

            bool waits = false;

            foreach (var (column, note, _) in WholeChords.Value ? chord : chord.Take(1))
            {
                if (held.ContainsKey(column.Action.Value))
                {
                    // a key has to be up before it can be pressed again, otherwise that is not in the replay.
                    release(column.Action.Value);
                    waits = true;
                }
                else
                    hold(column, note);
            }

            if (waits)
                repeats.Enqueue(key);

            void hold(Column column, DrawableHitObject note)
            {
                if (note is DrawableHoldNote holdNote)
                    pressColumn(column.Action.Value, holdNote.HitObject.EndTime, true);
                else
                    pressColumn(column.Action.Value, time + hold_time * playfield.Clock.Rate, false);
            }
        }

        /// <summary>
        /// The note of a column which a key would hit. As in <see cref="OrderedHitPolicy"/>, a note cannot be hit any more once it is time for the next one.
        /// </summary>
        private static DrawableHitObject? nextNote(Column column, double time)
        {
            DrawableHitObject? found = null;

            foreach (var h in column.HitObjectContainer.AliveObjects)
            {
                if (h is DrawableHoldNote hold ? hold.Head.Judged : h.Judged)
                    continue;

                if (h is not (DrawableNote or DrawableHoldNote))
                    continue;

                if (found != null && time < h.HitObject.StartTime)
                    break;

                found = h;
            }

            return found;
        }

        private static HitWindows windowsOf(DrawableHitObject note) => note is DrawableHoldNote hold ? hold.Head.HitObject.HitWindows : note.HitObject.HitWindows;

        private void pressColumn(ManiaAction column, double until, bool holdNote)
        {
            held[column] = (until, holdNote);
            inputManager.PressTranslated(column);
        }

        private void release(ManiaAction column)
        {
            held.Remove(column);
            inputManager.ReleaseTranslated(column);
        }
    }
}
