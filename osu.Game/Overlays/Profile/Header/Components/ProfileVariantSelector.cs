// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using System.Linq;
using osu.Framework.Allocation;
using osu.Framework.Bindables;
using osu.Framework.Extensions;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Containers;
using osu.Framework.Graphics.Shapes;
using osu.Framework.Input.Events;
using osu.Game.Graphics;
using osu.Game.Graphics.Containers;
using osu.Game.Graphics.Sprites;
using osu.Game.Online.API.Requests;
using osuTK;

namespace osu.Game.Overlays.Profile.Header.Components
{
    /// <summary>
    /// Switches a profile between normal, relax and autopilot statistics.
    /// </summary>
    public partial class ProfileVariantSelector : FillFlowContainer
    {
        [Resolved]
        private UserProfileOverlay? profileOverlay { get; set; }

        public readonly Bindable<UserProfileData?> User = new Bindable<UserProfileData?>();

        public ProfileVariantSelector()
        {
            AutoSizeAxes = Axes.Both;
            Direction = FillDirection.Horizontal;
            Spacing = new Vector2(5, 0);

            Children = Enum.GetValues<TsgVariant>().Select(v => new VariantButton(v)
            {
                Action = () => select(v)
            }).ToArray();
        }

        protected override void LoadComplete()
        {
            base.LoadComplete();

            User.BindValueChanged(user => updateState(user.NewValue), true);
        }

        private void select(TsgVariant variant)
        {
            if (User.Value != null && variant != User.Value.User.Variant)
                profileOverlay?.ShowUser(User.Value.User, User.Value.Ruleset, variant);
        }

        private void updateState(UserProfileData? data)
        {
            var buttons = Children.OfType<VariantButton>().ToArray();

            foreach (var button in buttons)
            {
                button.Alpha = data != null && button.Variant.ExistsFor(data.Ruleset) ? 1 : 0;
                button.Active.Value = data?.User.Variant == button.Variant;
            }

            // nothing to choose from in osu!mania.
            Alpha = buttons.Count(b => b.Alpha > 0) > 1 ? 1 : 0;
        }

        public partial class VariantButton : OsuClickableContainer
        {
            public readonly TsgVariant Variant;

            public readonly BindableBool Active = new BindableBool();

            private readonly Box background;
            private readonly OsuSpriteText text;

            [Resolved]
            private OverlayColourProvider colourProvider { get; set; } = null!;

            public VariantButton(TsgVariant variant)
            {
                Variant = variant;

                AutoSizeAxes = Axes.X;
                Height = 24;
                Masking = true;
                CornerRadius = 12;

                Children = new Drawable[]
                {
                    background = new Box { RelativeSizeAxes = Axes.Both },
                    text = new OsuSpriteText
                    {
                        Anchor = Anchor.Centre,
                        Origin = Anchor.Centre,
                        Margin = new MarginPadding { Horizontal = 14 },
                        Text = variant.GetDescription(),
                    },
                };
            }

            protected override void LoadComplete()
            {
                base.LoadComplete();

                Active.BindValueChanged(_ => updateColours(), true);
                FinishTransforms(true);
            }

            protected override bool OnHover(HoverEvent e)
            {
                updateColours();
                return base.OnHover(e);
            }

            protected override void OnHoverLost(HoverLostEvent e)
            {
                updateColours();
                base.OnHoverLost(e);
            }

            private void updateColours()
            {
                background.FadeColour(Active.Value ? colourProvider.Highlight1 : IsHovered ? colourProvider.Background3 : colourProvider.Background6, 200, Easing.OutQuint);
                text.FadeColour(Active.Value ? colourProvider.Background6 : colourProvider.Content1, 200, Easing.OutQuint);
                text.Font = OsuFont.GetFont(size: 13, weight: Active.Value ? FontWeight.Bold : FontWeight.SemiBold);
            }
        }
    }
}
