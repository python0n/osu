// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using System.Collections.Generic;
using System.Linq;
using osu.Framework.Allocation;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Containers;
using osu.Framework.Localisation;
using osu.Game.Graphics;
using osu.Game.Graphics.Containers;
using osu.Game.Graphics.Sprites;
using osu.Game.Graphics.UserInterfaceV2;
using osu.Game.Localisation;
using osu.Game.Online.API;
using osu.Game.Online.API.Requests;
using osu.Game.Online.API.Requests.Responses;
using osu.Game.Overlays;
using osu.Game.Rulesets;
using osu.Game.Rulesets.Mods;
using osu.Game.Rulesets.UI;
using osuTK;

namespace osu.Game.Screens.Training
{
    /// <summary>
    /// Practice of a skill the player chooses, with mods: how they do in each of them and maps for the chosen one.
    /// </summary>
    public partial class TrainingPractice : CompositeDrawable
    {
        private const int columns = 4;
        private const float gap = 8;

        private static readonly string[] mods = { @"HD", @"HR", @"DT", @"EZ" };

        /// <summary>With acronyms of the chosen mods.</summary>
        public Action<APITrainingPlan.Map, IReadOnlyList<string>>? PlayMap;

        /// <summary>The first answer came, so there is something to show.</summary>
        public Action? Answered;

        [Resolved]
        private IAPIProvider api { get; set; } = null!;

        [Resolved]
        private OverlayColourProvider colours { get; set; } = null!;

        private readonly List<string> chosenMods = new List<string>();
        private readonly Dictionary<string, ModSwitchSmall> switches = new Dictionary<string, ModSwitchSmall>();
        private string? chosen;
        private int harder;
        private int seed;
        private int question;

        private FillFlowContainer modRow = null!;
        private OsuSpriteText level = null!;
        private FillFlowContainer skills = null!;
        private FillFlowContainer details = null!;

        public TrainingPractice()
        {
            RelativeSizeAxes = Axes.X;
            AutoSizeAxes = Axes.Y;
        }

        [BackgroundDependencyLoader]
        private void load(RulesetStore rulesets)
        {
            var flow = TrainingSection.CreateFlow(14);
            flow.Children = new Drawable[]
            {
                TrainingSection.CreateText(
                                   TsgText.Of(@"Choose what you want to train and with which mods. The stars show how hard maps of this kind you pass cleanly, so you can see what is behind. Kinds of maps come from votes of osu! players."), 15)
                               .With(t => t.Colour = colours.Content2),
                modRow = new FillFlowContainer { RelativeSizeAxes = Axes.X, AutoSizeAxes = Axes.Y, Spacing = new Vector2(8) },
                skills = new FillFlowContainer { RelativeSizeAxes = Axes.X, AutoSizeAxes = Axes.Y, Spacing = new Vector2(gap) },
                details = TrainingSection.CreateFlow(8),
            };
            InternalChild = flow;

            var ruleset = rulesets.GetRuleset(0)?.CreateInstance();

            foreach (string acronym in mods)
            {
                if (ruleset?.CreateModFromAcronym(acronym) is not Mod mod) continue;

                modRow.Add(new OsuClickableContainer
                {
                    Size = new Vector2(ModSwitchSmall.DEFAULT_SIZE * 0.85f),
                    TooltipText = mod.Name,
                    Action = () => toggle(acronym),
                    Child = switches[acronym] = new ModSwitchSmall(mod) { Scale = new Vector2(0.85f) },
                });
            }

            modRow.Add(level = new OsuSpriteText { Font = OsuFont.Default.With(size: 15), Colour = colours.Content2, Margin = new MarginPadding { Top = 17, Left = 8 } });
        }

        private void toggle(string mod)
        {
            if (!chosenMods.Remove(mod))
            {
                chosenMods.Add(mod);
                // one makes everything bigger, the other smaller
                if (mod == @"EZ") chosenMods.Remove(@"HR");
                if (mod == @"HR") chosenMods.Remove(@"EZ");
            }

            foreach ((string acronym, var shown) in switches)
                shown.Active.Value = chosenMods.Contains(acronym);

            harder = 0;
            Refresh();
        }

        private void choose(string skill)
        {
            chosen = chosen == skill ? null : skill;
            harder = 0;
            Refresh();
        }

        /// <summary>Asks for the levels, and for maps when a skill is chosen.</summary>
        public void Refresh()
        {
            int current = ++question;
            var request = new GetTrainingPracticeRequest(chosen, chosenMods, harder, seed);
            request.Success += answer =>
            {
                if (current != question) return;

                show(answer);
                Answered?.Invoke();
            };
            api.Queue(request);
        }

        private void show(APITrainingPractice answer)
        {
            level.Text = answer.Level is double stars
                ? chosenMods.Count == 0 ? TsgText.Of(@"Your level without mods: {0:0.0} stars", stars) : TsgText.Of(@"Your level with these mods: {0:0.0} stars", stars)
                : TsgText.Of(@"You have played too little with these mods to say. The maps are a bit easier than usual.");

            skills.ChildrenEnumerable = answer.Skills.Where(s => TrainingSkill.Describe(s.Key) != null).Select(s => new Container
            {
                RelativeSizeAxes = Axes.X,
                // the gaps are inside, so that four always fit
                Width = 1f / columns - 0.0105f * (columns - 1) / columns,
                Height = TrainingSkill.HEIGHT,
                Child = new TrainingSkill(s, s.Key == answer.Chosen?.Skill, s.Key == answer.Weakest) { RelativeSizeAxes = Axes.X, Action = () => choose(s.Key) },
            });

            details.Clear();
            if (answer.Chosen == null || TrainingSkill.Describe(answer.Chosen.Skill) is not (LocalisableString name, LocalisableString what, LocalisableString how)) return;

            bool speed = answer.Chosen.BPM != null;
            var used = chosenMods.ToList();

            details.Add(new OsuSpriteText { Text = name, Font = OsuFont.Default.With(size: 18, weight: FontWeight.Bold), Margin = new MarginPadding { Top = 6 } });

            var text = TrainingSection.CreateText(what, 15);
            text.AddText(@" ");
            text.AddText(how);
            details.Add(text);

            if (answer.Chosen.Maps.Count == 0)
                details.Add(TrainingSection.CreateText(TsgText.Of(@"There are no fitting maps right now. Try easier or harder ones."), 14));
            foreach (var map in answer.Chosen.Maps)
                details.Add(new TrainingMapRow(map, m => PlayMap?.Invoke(m, used)));

            details.Add(new FillFlowContainer
            {
                RelativeSizeAxes = Axes.X,
                AutoSizeAxes = Axes.Y,
                Spacing = new Vector2(10),
                Margin = new MarginPadding { Top = 6 },
                Children = new Drawable[]
                {
                    button(speed ? @"Slower" : @"Easier", () => harder = Math.Max(-20, harder - 1)),
                    button(speed ? @"Faster" : @"Harder", () => harder = Math.Min(20, harder + 1)),
                    button(@"Other maps", () => seed = (seed + 1) % 1_000_000),
                    new OsuSpriteText
                    {
                        Text = answer.Chosen.BPM is int bpm ? TsgText.Of(@"Around {0} BPM and {1:0.0} stars", bpm, answer.Chosen.Stars) : TsgText.Of(@"Maps around {0:0.0} stars", answer.Chosen.Stars),
                        Font = OsuFont.Default.With(size: 15),
                        Colour = colours.Content2,
                        Margin = new MarginPadding { Top = 12, Left = 6 },
                    },
                }
            });
        }

        private Drawable button(string text, Action change) => new RoundedButton
        {
            Width = 150,
            Text = TsgText.Of(text),
            Action = () =>
            {
                change();
                Refresh();
            },
        };
    }
}
