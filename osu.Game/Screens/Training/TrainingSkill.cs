// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using osu.Framework.Allocation;
using osu.Framework.Extensions.Color4Extensions;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Containers;
using osu.Framework.Graphics.Shapes;
using osu.Framework.Graphics.Sprites;
using osu.Framework.Input.Events;
using osu.Framework.Localisation;
using osu.Game.Beatmaps;
using osu.Game.Beatmaps.Drawables;
using osu.Game.Graphics;
using osu.Game.Graphics.Containers;
using osu.Game.Graphics.Sprites;
using osu.Game.Localisation;
using osu.Game.Online.API.Requests.Responses;
using osu.Game.Overlays;
using osuTK;
using osuTK.Graphics;

namespace osu.Game.Screens.Training
{
    /// <summary>
    /// One skill to choose: its name, the level of the player in it and minutes played today.
    /// </summary>
    public partial class TrainingSkill : OsuClickableContainer
    {
        public const float HEIGHT = 58;

        public readonly string Key;

        private readonly APITrainingPractice.Skill skill;
        private readonly bool chosen;
        private readonly bool weakest;

        private Box hover = null!;

        public TrainingSkill(APITrainingPractice.Skill skill, bool chosen, bool weakest)
        {
            this.skill = skill;
            this.chosen = chosen;
            this.weakest = weakest;
            Key = skill.Key;
            Height = HEIGHT;
        }

        /// <summary>Name, what it is and how to practise it. Null for a skill from a newer server.</summary>
        public static (LocalisableString Name, LocalisableString What, LocalisableString How)? Describe(string key) => key switch
        {
            @"jumps" => (TsgText.Of(@"Jumps"), TsgText.Of(@"Circles far apart, each of them a separate move."),
                TsgText.Of(@"Stop on every circle instead of sweeping through it. When you overshoot all the time, take easier maps.")),
            @"flow" => (TsgText.Of(@"Flow aim"), TsgText.Of(@"Notes close in time, joined into one smooth move."),
                TsgText.Of(@"Do not stop on the notes, lead the cursor at an even speed.")),
            @"control" => (TsgText.Of(@"Aim control"), TsgText.Of(@"Sudden changes of distance and direction."),
                TsgText.Of(@"Look ahead and slow your hand down before a small gap. It is better to play it calmly on an easier map.")),
            @"streams" => (TsgText.Of(@"Streams"), TsgText.Of(@"Long runs of notes tapped with two fingers."),
                TsgText.Of(@"Keep your hand loose. When it gets stiff, finish the map and take a break. Faster means 5 BPM more.")),
            @"speed" => (TsgText.Of(@"Speed"), TsgText.Of(@"Tapping a bit faster than the streams you can hold."),
                TsgText.Of(@"A few minutes and a break. Your accuracy can be worse here. Faster means 5 BPM more.")),
            @"bursts" => (TsgText.Of(@"Bursts"), TsgText.Of(@"Short runs of a few fast notes."),
                TsgText.Of(@"Hit the first note on time and the rest will follow. Faster means 5 BPM more.")),
            @"finger" => (TsgText.Of(@"Finger control"), TsgText.Of(@"Rhythms which change all the time."),
                TsgText.Of(@"Tap what you hear in the music. When you start guessing, take easier maps.")),
            @"alt" => (TsgText.Of(@"Alternating"), TsgText.Of(@"Rhythms so quick that both fingers work all the time."),
                TsgText.Of(@"Tap in turns from the first note to the last, in slower parts too.")),
            @"tech" => (TsgText.Of(@"Tech"), TsgText.Of(@"Unusual sliders and patterns you rarely meet."),
                TsgText.Of(@"Play the same map a few times. The first try is only to get to know it.")),
            @"precision" => (TsgText.Of(@"Precision"), TsgText.Of(@"Small circles."),
                TsgText.Of(@"Slower and more carefully than usual. Hard Rock makes the circles smaller on every map.")),
            @"reading" => (TsgText.Of(@"Reading"), TsgText.Of(@"Notes which are dense or cover each other."),
                TsgText.Of(@"Follow the approach circles and the numbers. Easy trains it too, because the notes stay longer on the screen.")),
            _ => null,
        };

        [BackgroundDependencyLoader]
        private void load(OverlayColourProvider colours, OsuColour osuColours)
        {
            Content.CornerRadius = 8;
            Content.Masking = true;
            Content.BorderThickness = chosen ? 3 : 0;
            Content.BorderColour = colours.Highlight1;

            AddRange(new Drawable[]
            {
                new Box { RelativeSizeAxes = Axes.Both, Colour = chosen ? colours.Background2 : colours.Background3 },
                hover = new Box { RelativeSizeAxes = Axes.Both, Colour = colours.Highlight1.Opacity(0.12f), Alpha = 0 },
                new OsuSpriteText
                {
                    Text = Describe(Key)?.Name ?? default,
                    Font = OsuFont.Default.With(size: 17, weight: FontWeight.Bold),
                    Position = new Vector2(12, 9),
                },
                new FillFlowContainer
                {
                    AutoSizeAxes = Axes.Both,
                    Anchor = Anchor.BottomLeft,
                    Origin = Anchor.BottomLeft,
                    Margin = new MarginPadding { Left = 12, Bottom = 8 },
                    Spacing = new Vector2(7),
                    Children = new[]
                    {
                        skill.Level is double level
                            ? new StarRatingDisplay(new StarDifficulty(level, 0), StarRatingDisplaySize.Small) { Anchor = Anchor.CentreLeft, Origin = Anchor.CentreLeft }
                            : new OsuSpriteText
                            {
                                Text = TsgText.Of(@"too few plays"), Font = OsuFont.Default.With(size: 13), Colour = colours.Content2, Anchor = Anchor.CentreLeft, Origin = Anchor.CentreLeft,
                            },
                        note(TsgText.Of(@"behind"), osuColours.Orange1, weakest),
                        note(TsgText.Of(@"{0} min today", skill.Minutes), osuColours.Lime1, skill.Minutes > 0),
                    }
                },
                new SpriteIcon
                {
                    Icon = FontAwesome.Solid.Check,
                    Size = new Vector2(12),
                    Colour = colours.Highlight1,
                    Anchor = Anchor.TopRight,
                    Origin = Anchor.TopRight,
                    Position = new Vector2(-11, 11),
                    Alpha = chosen ? 1 : 0,
                },
            });

            TooltipText = Describe(Key)?.What ?? default;
        }

        private static Drawable note(LocalisableString text, Color4 colour, bool shown) => new OsuSpriteText
        {
            Text = text,
            Font = OsuFont.Default.With(size: 13, weight: FontWeight.SemiBold),
            Colour = colour,
            Anchor = Anchor.CentreLeft,
            Origin = Anchor.CentreLeft,
            Alpha = shown ? 1 : 0,
        };

        protected override bool OnHover(HoverEvent e)
        {
            hover.FadeIn(150);
            return base.OnHover(e);
        }

        protected override void OnHoverLost(HoverLostEvent e)
        {
            hover.FadeOut(150);
            base.OnHoverLost(e);
        }
    }
}
