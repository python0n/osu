// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using osu.Framework.Allocation;
using osu.Framework.Bindables;
using osu.Framework.Extensions.Color4Extensions;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Containers;
using osu.Framework.Graphics.Shapes;
using osu.Framework.Graphics.Sprites;
using osu.Framework.Input.Events;
using osu.Framework.Localisation;
using osu.Game.Beatmaps;
using osu.Game.Beatmaps.Drawables;
using osu.Game.Configuration;
using osu.Game.Graphics;
using osu.Game.Graphics.Sprites;
using osu.Game.Graphics.UserInterface;
using osu.Game.Localisation;
using osu.Game.Online;
using osu.Game.Online.API.Requests.Responses;
using osu.Game.Overlays;
using osuTK;

namespace osu.Game.Screens.Training
{
    /// <summary>
    /// A map proposed for an exercise: a click downloads it, or opens it when it is on this computer.
    /// </summary>
    public partial class TrainingMapRow : OsuAnimatedButton
    {
        private readonly APITrainingPlan.Map map;
        private readonly Action<APITrainingPlan.Map> play;
        private readonly APIBeatmapSet set;

        private BeatmapDownloadTracker tracker = null!;
        private Box progress = null!;
        private SpriteIcon icon = null!;
        private OsuSpriteText label = null!;

        [Resolved]
        private BeatmapModelDownloader downloader { get; set; } = null!;

        private readonly Bindable<bool> noVideo = new Bindable<bool>();

        [Resolved]
        private OsuColour osuColours { get; set; } = null!;

        public TrainingMapRow(APITrainingPlan.Map map, Action<APITrainingPlan.Map> play)
        {
            this.map = map;
            this.play = play;
            set = new APIBeatmapSet { OnlineID = map.SetID, Artist = map.Artist, Title = map.Title };

            RelativeSizeAxes = Axes.X;
            Height = 36;
        }

        [BackgroundDependencyLoader]
        private void load(OverlayColourProvider colours, OsuConfigManager config)
        {
            config.BindWith(OsuSetting.PreferNoVideo, noVideo);
            Content.CornerRadius = 6;

            AddRange(new Drawable[]
            {
                tracker = new BeatmapDownloadTracker(set),
                new Box { RelativeSizeAxes = Axes.Both, Colour = colours.Background3, Depth = 1 },
                progress = new Box { RelativeSizeAxes = Axes.Both, Width = 0, Colour = colours.Highlight1.Opacity(0.35f) },
                new GridContainer
                {
                    RelativeSizeAxes = Axes.Both,
                    Padding = new MarginPadding { Horizontal = 10 },
                    ColumnDimensions = new[]
                    {
                        new Dimension(GridSizeMode.Absolute, 66),
                        new Dimension(),
                        new Dimension(GridSizeMode.Absolute, 190),
                        new Dimension(GridSizeMode.Absolute, 92),
                    },
                    Content = new[]
                    {
                        new Drawable[]
                        {
                            new StarRatingDisplay(new StarDifficulty(map.Stars, 0), StarRatingDisplaySize.Small) { Anchor = Anchor.CentreLeft, Origin = Anchor.CentreLeft },
                            new TruncatingSpriteText
                            {
                                RelativeSizeAxes = Axes.X,
                                Anchor = Anchor.CentreLeft,
                                Origin = Anchor.CentreLeft,
                                Text = $@"{map.Artist} - {map.Title} [{map.DifficultyName}]",
                                Font = OsuFont.Default.With(size: 15, weight: FontWeight.SemiBold),
                                Padding = new MarginPadding { Right = 12 },
                            },
                            new OsuSpriteText
                            {
                                Anchor = Anchor.CentreRight,
                                Origin = Anchor.CentreRight,
                                Text = $@"{map.BPM:0} BPM  CS {map.CircleSize:0.#}  {map.Length / 60}:{map.Length % 60:00}",
                                Font = OsuFont.Default.With(size: 14),
                                Colour = colours.Content2,
                            },
                            new FillFlowContainer
                            {
                                AutoSizeAxes = Axes.Both,
                                Anchor = Anchor.CentreRight,
                                Origin = Anchor.CentreRight,
                                Direction = FillDirection.Horizontal,
                                Spacing = new Vector2(6),
                                Children = new Drawable[]
                                {
                                    label = new OsuSpriteText { Font = OsuFont.Default.With(size: 15, weight: FontWeight.Bold), Anchor = Anchor.CentreLeft, Origin = Anchor.CentreLeft },
                                    icon = new SpriteIcon { Size = new Vector2(13), Anchor = Anchor.CentreLeft, Origin = Anchor.CentreLeft },
                                }
                            },
                        }
                    }
                },
            });

            Action = () =>
            {
                if (tracker.State.Value == DownloadState.LocallyAvailable)
                    play(map);
                else if (tracker.State.Value == DownloadState.NotDownloaded)
                    downloader.Download(set, noVideo.Value);
            };
        }

        protected override void LoadComplete()
        {
            base.LoadComplete();

            tracker.State.BindValueChanged(state => updateState(state.NewValue), true);
            tracker.Progress.BindValueChanged(p =>
            {
                if (tracker.State.Value == DownloadState.Downloading)
                    progress.ResizeWidthTo((float)p.NewValue, 200, Easing.OutQuint);
            }, true);
        }

        private void updateState(DownloadState state)
        {
            bool here = state == DownloadState.LocallyAvailable;
            bool waiting = state == DownloadState.Downloading || state == DownloadState.Importing;

            if (state == DownloadState.Importing) progress.ResizeWidthTo(1, 200, Easing.OutQuint);
            if (!waiting) progress.ResizeWidthTo(0, 200, Easing.OutQuint);

            label.Text = waiting ? (LocalisableString)@"..." : here ? TsgText.Of(@"Play") : TsgText.Of(@"Download");
            icon.Icon = here ? FontAwesome.Solid.Play : FontAwesome.Solid.Download;
            label.Colour = icon.Colour = here ? osuColours.Lime1 : osuColours.Blue1;
            TooltipText = here ? TsgText.Of(@"Open this map in song select") : TsgText.Of(@"Download this map");
        }

        protected override bool OnHover(HoverEvent e)
        {
            icon.ScaleTo(1.2f, 200, Easing.OutQuint);
            return base.OnHover(e);
        }

        protected override void OnHoverLost(HoverLostEvent e)
        {
            icon.ScaleTo(1, 200, Easing.OutQuint);
            base.OnHoverLost(e);
        }
    }
}
