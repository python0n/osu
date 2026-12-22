// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using System.Linq;
using osu.Framework.Allocation;
using osu.Framework.Bindables;
using osu.Framework.Graphics;
using osu.Game.Online.API.Requests;

namespace osu.Game.Overlays.Profile.Header.Components
{
    /// <summary>
    /// Switches a profile between normal, relax and autopilot statistics.
    /// </summary>
    public partial class ProfileVariantSelector : TabControlOverlayHeader<TsgVariant>.OverlayHeaderTabControl
    {
        [Resolved]
        private UserProfileOverlay? profileOverlay { get; set; }

        public readonly Bindable<UserProfileData?> User = new Bindable<UserProfileData?>();

        private bool updating;

        protected override void LoadComplete()
        {
            base.LoadComplete();

            User.BindValueChanged(user => updateState(user.NewValue), true);
            Current.BindValueChanged(variant =>
            {
                if (!updating && User.Value != null && variant.NewValue != User.Value.User.Variant)
                    profileOverlay?.ShowUser(User.Value.User, User.Value.Ruleset, variant.NewValue);
            });
        }

        private void updateState(UserProfileData? data)
        {
            var existing = Enum.GetValues<TsgVariant>().Where(v => data != null && v.ExistsFor(data.Ruleset)).ToArray();

            updating = true;

            if (existing.Length > 0)
            {
                Items = existing;
                Current.Value = data!.User.Variant;
            }

            updating = false;

            // nothing to choose from in osu!mania.
            Alpha = existing.Length > 1 ? 1 : 0;
        }
    }
}
