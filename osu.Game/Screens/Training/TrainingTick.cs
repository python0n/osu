// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using osu.Framework.Allocation;
using osu.Framework.Bindables;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Containers;
using osu.Framework.Graphics.Shapes;
using osu.Framework.Graphics.Sprites;
using osu.Framework.Graphics.Cursor;
using osu.Framework.Input.Events;
using osu.Framework.Localisation;
using osu.Game.Graphics;
using osu.Game.Graphics.UserInterface;
using osu.Game.Localisation;
using osu.Game.Overlays;
using osuTK;
using osuTK.Graphics;

namespace osu.Game.Screens.Training
{
    /// <summary>
    /// The circle of an exercise: empty, or with a tick when the exercise is done.
    /// </summary>
    public partial class TrainingTick : ClickableContainer, IHasTooltip
    {
        public readonly BindableBool Done = new BindableBool();

        /// <summary>False when enough was played, so the tick can not be taken back.</summary>
        public bool Removable = true;

        public LocalisableString TooltipText => !Done.Value ? TsgText.Of(@"Click to tick it for today") : Removable ? TsgText.Of(@"Click to take the tick back") : TsgText.Of(@"done");

        private CircularContainer circle = null!;
        private Box fill = null!;
        private SpriteIcon tick = null!;

        [Resolved]
        private OverlayColourProvider colours { get; set; } = null!;

        [Resolved]
        private OsuColour osuColours { get; set; } = null!;

        public TrainingTick()
        {
            Size = new Vector2(34);
        }

        [BackgroundDependencyLoader]
        private void load()
        {
            Children = new Drawable[]
            {
                circle = new CircularContainer
                {
                    RelativeSizeAxes = Axes.Both,
                    Anchor = Anchor.Centre,
                    Origin = Anchor.Centre,
                    Masking = true,
                    BorderThickness = 3,
                    BorderColour = colours.Highlight1,
                    Children = new Drawable[]
                    {
                        fill = new Box { RelativeSizeAxes = Axes.Both, Colour = colours.Background3 },
                        tick = new SpriteIcon { Icon = FontAwesome.Solid.Check, Size = new Vector2(17), Anchor = Anchor.Centre, Origin = Anchor.Centre, Colour = Color4.White, Alpha = 0 },
                    }
                },
                new HoverClickSounds(HoverSampleSet.Button),
            };
        }

        protected override void LoadComplete()
        {
            base.LoadComplete();

            Done.BindValueChanged(done => update(done.NewValue, 500), false);
            update(Done.Value, 0);
        }

        private void update(bool done, double duration)
        {
            fill.FadeColour(done ? osuColours.Green2 : colours.Background3, duration, Easing.OutQuint);
            tick.FadeTo(done ? 1 : 0, duration / 2);
            tick.ScaleTo(done ? 1 : 0.3f, duration, Easing.OutElasticHalf);
            circle.TransformTo(nameof(BorderColour), (osu.Framework.Graphics.Colour.ColourInfo)(done ? osuColours.Green1 : colours.Highlight1), duration, Easing.OutQuint);

            if (done && duration > 0)
                circle.ScaleTo(1.25f).ScaleTo(1, duration, Easing.OutElasticHalf);
        }

        protected override bool OnHover(HoverEvent e)
        {
            circle.ScaleTo(1.08f, 200, Easing.OutQuint);
            return base.OnHover(e);
        }

        protected override void OnHoverLost(HoverLostEvent e)
        {
            circle.ScaleTo(1, 200, Easing.OutQuint);
            base.OnHoverLost(e);
        }
    }
}
