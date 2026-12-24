// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System.Linq;
using osu.Framework.Extensions.IEnumerableExtensions;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Containers;
using osu.Framework.Graphics.Cursor;
using osu.Framework.Localisation;
using osu.Game.Online.API.Requests.Responses;
using osu.Game.Overlays.Profile.Sections.Recent;
using osu.Game.Resources.Localisation.Web;
using osuTK;

namespace osu.Game.Overlays.Profile.Sections
{
    public partial class MedalsSection : ProfileSection
    {
        public override LocalisableString Title => UsersStrings.ShowExtraMedalsTitle;

        public override string Identifier => @"medals";

        private readonly FillFlowContainer<ProfileMedal> medals;

        public MedalsSection()
        {
            Child = medals = new FillFlowContainer<ProfileMedal>
            {
                RelativeSizeAxes = Axes.X,
                AutoSizeAxes = Axes.Y,
                Direction = FillDirection.Full,
                Spacing = new Vector2(10),
            };
        }

        protected override void LoadComplete()
        {
            base.LoadComplete();

            User.BindValueChanged(user =>
            {
                medals.Clear();
                user.NewValue?.User.Achievements?.Where(a => a.Slug != null).ForEach(a => medals.Add(new ProfileMedal(a)));
            }, true);
        }

        private partial class ProfileMedal : Container, IHasTooltip
        {
            public LocalisableString TooltipText { get; }

            public ProfileMedal(APIUserAchievement achievement)
            {
                Size = new Vector2(55, 60);
                TooltipText = string.IsNullOrEmpty(achievement.Description) ? achievement.Name ?? string.Empty : $"{achievement.Name}: {achievement.Description}";

                Child = new DelayedLoadWrapper(() => new MedalIcon(achievement.Slug!)
                {
                    RelativeSizeAxes = Axes.Both,
                    FillMode = FillMode.Fit,
                    Anchor = Anchor.Centre,
                    Origin = Anchor.Centre,
                })
                {
                    RelativeSizeAxes = Axes.Both,
                };
            }
        }
    }
}
