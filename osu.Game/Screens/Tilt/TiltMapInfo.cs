// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using System.Linq;
using osu.Framework.Allocation;
using osu.Framework.Bindables;
using osu.Framework.Extensions.Color4Extensions;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Containers;
using osu.Framework.Graphics.Shapes;
using osu.Framework.Localisation;
using osu.Game.Beatmaps;
using osu.Game.Beatmaps.Drawables;
using osu.Game.Configuration;
using osu.Game.Database;
using osu.Game.Graphics;
using osu.Game.Graphics.Sprites;
using osu.Game.Localisation;
using osu.Game.Online;
using osu.Game.Online.API.Requests.Responses;
using osu.Game.Overlays;
using osuTK;
using osuTK.Graphics;

namespace osu.Game.Screens.Tilt
{
    /// <summary>
    /// The map which is about to be played: downloads it, for the player and for the one who watches.
    /// </summary>
    public partial class TiltMapInfo : CompositeDrawable
    {
        public readonly APIDuel.Playing Playing;

        /// <summary>
        /// The map is on this computer.
        /// </summary>
        public Action? Ready;

        private readonly APIBeatmapSet set;

        private BeatmapDownloadTracker tracker = null!;
        private Box progress = null!;
        private OsuSpriteText status = null!;

        [Resolved]
        private BeatmapModelDownloader downloader { get; set; } = null!;

        [Resolved]
        private BeatmapManager beatmaps { get; set; } = null!;

        [Resolved]
        private RealmAccess realm { get; set; } = null!;

        private readonly Bindable<bool> noVideo = new Bindable<bool>();

        public TiltMapInfo(APIDuel.Playing playing)
        {
            Playing = playing;
            var map = playing.Beatmap;
            set = new APIBeatmapSet { OnlineID = map.SetID, Artist = map.Artist, Title = map.Title, Covers = TiltMapCard.BeatmapSetOnlineCovers(map.SetID) };

            Size = new Vector2(560, 132);
            Masking = true;
            CornerRadius = 14;
        }

        [BackgroundDependencyLoader]
        private void load(OverlayColourProvider colours, OsuConfigManager config)
        {
            config.BindWith(OsuSetting.PreferNoVideo, noVideo);

            var map = Playing.Beatmap;
            FillFlowContainer mods;

            InternalChildren = new Drawable[]
            {
                tracker = new BeatmapDownloadTracker(set),
                new Box { RelativeSizeAxes = Axes.Both, Colour = colours.Background4 },
                new DelayedLoadWrapper(() => new OnlineBeatmapSetCover(set) { RelativeSizeAxes = Axes.Both, FillMode = FillMode.Fill, Anchor = Anchor.Centre, Origin = Anchor.Centre }, 0) { RelativeSizeAxes = Axes.Both },
                new Box { RelativeSizeAxes = Axes.Both, Colour = Color4.Black.Opacity(0.62f) },
                new FillFlowContainer
                {
                    RelativeSizeAxes = Axes.Both,
                    Direction = FillDirection.Vertical,
                    Padding = new MarginPadding { Horizontal = 18, Vertical = 13 },
                    Spacing = new Vector2(5),
                    Children = new Drawable[]
                    {
                        new TruncatingSpriteText { RelativeSizeAxes = Axes.X, Text = $@"{map.Artist} - {map.Title}", Font = OsuFont.TorusAlternate.With(size: 22, weight: FontWeight.SemiBold) },
                        mods = new FillFlowContainer
                        {
                            RelativeSizeAxes = Axes.X,
                            Height = 24,
                            Direction = FillDirection.Horizontal,
                            Spacing = new Vector2(8),
                            Children = new Drawable[]
                            {
                                new StarRatingDisplay(new StarDifficulty(map.Stars, 0), StarRatingDisplaySize.Small) { Anchor = Anchor.CentreLeft, Origin = Anchor.CentreLeft },
                                new OsuSpriteText
                                {
                                    Text = $@"[{map.DifficultyName}]  {map.BPM:0} BPM  {map.Length / 60}:{map.Length % 60:00}",
                                    Font = OsuFont.Default.With(size: 16),
                                    Anchor = Anchor.CentreLeft,
                                    Origin = Anchor.CentreLeft,
                                },
                            }
                        },
                        new OsuSpriteText
                        {
                            Text = Playing.Power > 0
                                ? TsgText.Of(@"Power {0}: this much tilt, and 1 more for each percent of missed notes", Playing.Added)
                                : TsgText.Of(@"A breather: takes {0} tilt away, as long as you don't miss", -Playing.Added),
                            Font = OsuFont.Default.With(size: 14, weight: FontWeight.SemiBold),
                            Colour = TiltInfo.PowerColour(Playing.Power),
                        },
                        status = new OsuSpriteText { Font = OsuFont.Default.With(size: 14) },
                    }
                },
                progress = new Box { RelativeSizeAxes = Axes.X, Width = 0, Height = 4, Anchor = Anchor.BottomLeft, Origin = Anchor.BottomLeft, Colour = colours.Highlight1 },
            };

            foreach (string mod in Playing.Mods)
            {
                mods.Add(new CircularContainer
                {
                    AutoSizeAxes = Axes.Both,
                    Anchor = Anchor.CentreLeft,
                    Origin = Anchor.CentreLeft,
                    Masking = true,
                    Children = new Drawable[]
                    {
                        new Box { RelativeSizeAxes = Axes.Both, Colour = Color4Extensions.FromHex(@"ff5964") },
                        new OsuSpriteText { Text = mod == @"DT" ? FormattableString.Invariant($@"{Playing.Rate}x") : $@"+{mod}", Font = OsuFont.Default.With(size: 15, weight: FontWeight.Bold), Margin = new MarginPadding { Horizontal = 9, Vertical = 2 } },
                    }
                });
            }
        }

        private bool asked;
        private bool told;
        private int checksWithoutDownload;

        /// <summary>
        /// The difficulty on this computer, exactly the version the server knows.
        /// </summary>
        public BeatmapInfo? Local { get; private set; }

        /// <summary>
        /// The map is not here in the right version, and it could not be downloaded.
        /// </summary>
        public Action<LocalisableString>? Missing;

        protected override void LoadComplete()
        {
            base.LoadComplete();

            tracker.State.BindValueChanged(_ => Scheduler.AddOnce(update), true);
            tracker.Progress.BindValueChanged(p =>
            {
                if (tracker.State.Value == DownloadState.Downloading) progress.ResizeWidthTo((float)p.NewValue, 200, Easing.OutQuint);
            });

            // the state alone does not say when a download brought something else than expected, or nothing at all
            Scheduler.AddDelayed(() =>
            {
                if (told) return;

                checksWithoutDownload = asked && downloader.GetExistingDownload(set) == null ? checksWithoutDownload + 1 : 0;
                update();

                if (!told && checksWithoutDownload >= 5)
                    giveUp(TsgText.Of(@"This map could not be downloaded in the version the duel is played on."));
            }, 500, true);
        }

        public LocalisableString Status
        {
            set => status.Text = value;
        }

        private void update()
        {
            if (told) return;

            Local = find();

            if (Local != null)
            {
                told = true;
                progress.ResizeWidthTo(1, 200, Easing.OutQuint).FadeOut(400);
                Status = string.Empty;
                Ready?.Invoke();
                return;
            }

            Status = TsgText.Of(@"Downloading the map...");

            // before the first answer of the database the state is not known
            if (asked || (tracker.State.Value != DownloadState.NotDownloaded && tracker.State.Value != DownloadState.LocallyAvailable)) return;

            asked = true;

            int setId = Playing.Beatmap.SetID;
            var older = realm.Run(r => r.All<BeatmapSetInfo>().FirstOrDefault(s => s.OnlineID == setId && !s.DeletePending)?.Detach());

            if (older == null)
                downloader.Download(set, noVideo.Value);
            else if (older.Beatmaps.Any(b => b.Status == BeatmapOnlineStatus.LocallyModified))
                giveUp(TsgText.Of(@"You have edited this map, so the game leaves your version alone."));
            else
                downloader.DownloadAsUpdate(older, noVideo.Value);
        }

        private void giveUp(LocalisableString why)
        {
            told = true;
            Status = string.Empty;
            Missing?.Invoke(why);
        }

        private BeatmapInfo? find()
        {
            int id = Playing.Beatmap.ID;
            string hash = Playing.Beatmap.Checksum;

            if (hash.Length == 0) return beatmaps.QueryBeatmap(b => b.OnlineID == id);

            var found = beatmaps.QueryBeatmap(b => b.MD5Hash == hash);

            if (found == null || found.OnlineID == id) return found;

            // maps lose their number when nobody could say what they are at the time of the import, and without it no score is sent
            Guid local = found.ID;
            realm.Write(r =>
            {
                if (r.Find<BeatmapInfo>(local) is not BeatmapInfo map) return;

                map.OnlineID = id;
                map.OnlineMD5Hash = hash;
            });
            ((IWorkingBeatmapCache)beatmaps).Invalidate(found);

            return beatmaps.QueryBeatmap(b => b.MD5Hash == hash);
        }
    }
}
