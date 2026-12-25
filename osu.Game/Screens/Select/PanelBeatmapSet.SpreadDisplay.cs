// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System.Collections.Generic;
using osu.Framework.Allocation;
using osu.Framework.Bindables;
using osu.Framework.Extensions.LocalisationExtensions;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Containers;
using osu.Framework.Graphics.Shapes;
using osu.Framework.Graphics.Sprites;
using osu.Framework.Input.Events;
using osu.Framework.Localisation;
using osu.Game.Beatmaps;
using osu.Game.Configuration;
using osu.Game.Graphics;
using osu.Game.Graphics.Sprites;
using osu.Game.Graphics.UserInterface;
using osu.Game.Rulesets;
using osuTK;

namespace osu.Game.Screens.Select
{
    public partial class PanelBeatmapSet
    {
        public partial class SpreadDisplay : OsuAnimatedButton
        {
            public Bindable<BeatmapSetInfo?> BeatmapSet { get; } = new Bindable<BeatmapSetInfo?>();

            public IBindable<HashSet<BeatmapInfo>?> VisibleBeatmaps { get; } = new Bindable<HashSet<BeatmapInfo>?>();

            public BindableBool Expanded { get; } = new BindableBool();

            protected override Colour4 DimColour => Colour4.White;

            private readonly IBindable<BeatmapSetInfo?> scopedBeatmapSet = new Bindable<BeatmapSetInfo?>();
            private readonly Bindable<bool> showConvertedBeatmaps = new Bindable<bool>();

            private const double transition_duration = 200;

            [Resolved]
            private ISongSelect? songSelect { get; set; }

            [Resolved]
            private Bindable<RulesetInfo> ruleset { get; set; } = null!;

            [Resolved]
            private OsuColour colours { get; set; } = null!;

            [Resolved]
            private RulesetStore rulesets { get; set; } = null!;

            private FillFlowContainer flow = null!;
            private SpriteIcon icon = null!;

            private readonly List<BeatmapInfo> matchingBeatmaps = new List<BeatmapInfo>();
            private readonly Dictionary<int, Drawable> rulesetIconCache = new Dictionary<int, Drawable>();
            private readonly List<Circle> circlePool = new List<Circle>();
            private readonly List<OsuSpriteText> overflowTextPool = new List<OsuSpriteText>();

            public SpreadDisplay()
            {
                AutoSizeAxes = Axes.X;
                Height = 14;
                Content.CornerRadius = 5;

                Action = () =>
                {
                    if (BeatmapSet.Value != null && flow.Count > 0)
                        songSelect?.ScopeToBeatmapSet(BeatmapSet.Value);
                };
            }

            [BackgroundDependencyLoader]
            private void load(OsuConfigManager configManager)
            {
                Add(new FillFlowContainer
                {
                    AutoSizeAxes = Axes.X,
                    RelativeSizeAxes = Axes.Y,
                    Anchor = Anchor.CentreLeft,
                    Origin = Anchor.CentreLeft,
                    Direction = FillDirection.Horizontal,
                    Spacing = new Vector2(5),
                    Padding = new MarginPadding { Horizontal = 5 },
                    Children = new Drawable[]
                    {
                        flow = new FillFlowContainer
                        {
                            AutoSizeAxes = Axes.X,
                            RelativeSizeAxes = Axes.Y,
                            Direction = FillDirection.Horizontal,
                            Spacing = new Vector2(1),
                        },
                        icon = new SpriteIcon
                        {
                            Size = new Vector2(12),
                            Anchor = Anchor.CentreLeft,
                            Origin = Anchor.CentreLeft,
                            Icon = FontAwesome.Solid.Eye,
                            Alpha = 0,
                        }
                    }
                });

                if (songSelect != null)
                    scopedBeatmapSet.BindTo(songSelect.ScopedBeatmapSet);

                configManager.BindWith(OsuSetting.ShowConvertedBeatmaps, showConvertedBeatmaps);
            }

            protected override void LoadComplete()
            {
                base.LoadComplete();

                BeatmapSet.BindValueChanged(e => updateBeatmapSet(animated: e.OldValue != null));
                VisibleBeatmaps.BindValueChanged(_ => updateBeatmapSet(animated: true));
                showConvertedBeatmaps.BindValueChanged(_ => updateBeatmapSet(animated: true), true);
                Expanded.BindValueChanged(_ => updateEnabled());
                scopedBeatmapSet.BindValueChanged(_ => updateEnabled(), true);
                scopedBeatmapSet.BindDisabledChanged(_ => updateEnabled(), true);
                Enabled.BindValueChanged(_ => updateAppearance(), true);
                FinishTransforms(true);
            }

            private void updateBeatmapSet(bool animated)
            {
                if (BeatmapSet.Value == null)
                {
                    ClearTransforms(targetMember: nameof(Alpha));
                    Alpha = 0;
                    return;
                }

                flow.Clear(false);

                const int max_difficulties_before_collapsing = 12;

                matchingBeatmaps.Clear();
                var allBeatmaps = BeatmapSet.Value.Beatmaps;
                var currentRuleset = ruleset.Value;
                bool showConverted = showConvertedBeatmaps.Value;

                for (int i = 0; i < allBeatmaps.Count; i++)
                {
                    var beatmap = allBeatmaps[i];
                    if (beatmap.AllowGameplayWithRuleset(currentRuleset, showConverted))
                        matchingBeatmaps.Add(beatmap);
                }

                float targetAlpha = matchingBeatmaps.Count > 0 ? 1 : 0;

                if (animated)
                {
                    if (Alpha != targetAlpha)
                        this.FadeTo(targetAlpha, transition_duration, Easing.OutQuint);
                }
                else
                {
                    ClearTransforms(targetMember: nameof(Alpha));
                    Alpha = targetAlpha;
                }

                if (matchingBeatmaps.Count == 0)
                    return;

                var visibleBeatmaps = VisibleBeatmaps.Value;
                bool showVisible = (visibleBeatmaps?.Count ?? matchingBeatmaps.Count) <= max_difficulties_before_collapsing;
                bool showHidden = matchingBeatmaps.Count <= max_difficulties_before_collapsing;

                matchingBeatmaps.Sort(static (a, b) =>
                {
                    int rulesetComparison = a.Ruleset.OnlineID.CompareTo(b.Ruleset.OnlineID);
                    return rulesetComparison != 0 ? rulesetComparison : a.StarRating.CompareTo(b.StarRating);
                });

                int circleIndex = 0;
                int textIndex = 0;
                int groupStart = 0;

                while (groupStart < matchingBeatmaps.Count)
                {
                    int rulesetId = matchingBeatmaps[groupStart].Ruleset.OnlineID;
                    int groupEnd = groupStart + 1;

                    while (groupEnd < matchingBeatmaps.Count && matchingBeatmaps[groupEnd].Ruleset.OnlineID == rulesetId)
                        groupEnd++;

                    var rulesetIcon = getRulesetIcon(rulesetId);
                    rulesetIcon.Margin = new MarginPadding { Left = flow.Count > 0 ? 9 : 0 };
                    flow.Add(rulesetIcon);

                    int overflowVisible = 0;
                    int overflowHidden = 0;
                    bool? lastBeatmapVisible = null;

                    for (int i = groupStart; i < groupEnd; i++)
                    {
                        var beatmap = matchingBeatmaps[i];
                        bool visible = visibleBeatmaps?.Contains(beatmap) != false;

                        if ((visible && showVisible) || (!visible && showHidden))
                        {
                            var circle = rentCircle(ref circleIndex);
                            circle.Size = visible ? new Vector2(7, 12) : new Vector2(5, 10);
                            circle.Alpha = visible ? 1 : 0.5f;
                            circle.Colour = colours.ForStarDifficulty(beatmap.StarRating);
                            circle.Margin = new MarginPadding { Left = lastBeatmapVisible != null && lastBeatmapVisible != visible ? 1 : 0 };
                            flow.Add(circle);

                            lastBeatmapVisible = visible;
                        }
                        else
                        {
                            if (visible)
                                overflowVisible++;
                            else
                                overflowHidden++;
                        }
                    }

                    if (overflowVisible > 0)
                    {
                        var text = rentOverflowText(ref textIndex);
                        text.Text = overflowVisible.ToLocalisableString();
                        text.Alpha = 1;
                        flow.Add(text);
                    }

                    if (overflowHidden > 0)
                    {
                        var text = rentOverflowText(ref textIndex);
                        text.Text = LocalisableString.Interpolate($@"+{overflowHidden}");
                        text.Alpha = 0.7f;
                        flow.Add(text);
                    }

                    groupStart = groupEnd;
                }

                updateEnabled();
            }

            private Drawable getRulesetIcon(int rulesetId)
            {
                if (!rulesetIconCache.TryGetValue(rulesetId, out var rulesetIcon))
                {
                    rulesetIcon = rulesets.GetRuleset(rulesetId)?.CreateInstance().CreateIcon() ?? new SpriteIcon { Icon = FontAwesome.Regular.QuestionCircle };
                    rulesetIcon.Size = new Vector2(14);
                    rulesetIcon.Anchor = rulesetIcon.Origin = Anchor.CentreLeft;
                    rulesetIconCache[rulesetId] = rulesetIcon;
                }

                return rulesetIcon;
            }

            private Circle rentCircle(ref int circleIndex)
            {
                if (circleIndex < circlePool.Count)
                    return circlePool[circleIndex++];

                var circle = new Circle
                {
                    Anchor = Anchor.CentreLeft,
                    Origin = Anchor.CentreLeft,
                };
                circlePool.Add(circle);
                circleIndex++;
                return circle;
            }

            private OsuSpriteText rentOverflowText(ref int textIndex)
            {
                if (textIndex < overflowTextPool.Count)
                    return overflowTextPool[textIndex++];

                var text = new OsuSpriteText
                {
                    Anchor = Anchor.CentreLeft,
                    Origin = Anchor.CentreLeft,
                    Font = OsuFont.Style.Caption2,
                };
                overflowTextPool.Add(text);
                textIndex++;
                return text;
            }

            protected override void Dispose(bool isDisposing)
            {
                base.Dispose(isDisposing);

                foreach (var cachedIcon in rulesetIconCache.Values)
                {
                    if (cachedIcon.Parent == null)
                        cachedIcon.Dispose();
                }

                rulesetIconCache.Clear();

                for (int i = 0; i < circlePool.Count; i++)
                {
                    if (circlePool[i].Parent == null)
                        circlePool[i].Dispose();
                }

                circlePool.Clear();

                for (int i = 0; i < overflowTextPool.Count; i++)
                {
                    if (overflowTextPool[i].Parent == null)
                        overflowTextPool[i].Dispose();
                }

                overflowTextPool.Clear();
            }

            private void updateEnabled()
            {
                Enabled.Value = Expanded.Value && !scopedBeatmapSet.Disabled && scopedBeatmapSet.Value == null;
            }

            protected override bool OnMouseDown(MouseDownEvent e)
            {
                if (!Enabled.Value)
                    return false;

                base.OnMouseDown(e);
                return true;
            }

            protected override bool OnClick(ClickEvent e)
            {
                if (!Enabled.Value)
                    return false;

                // this is a crude workaround with an issue with `OsuAnimatedButton` that isn't easily fixable.
                // the issue is that when wanting to turn off the hover layer upon click, `HoverColour` can be set to a transparent colour,
                // *but* this has to happen *before* `base.OnClick()`.
                // this is because `base.OnClick()` uses `FlashColour()` to flash the button on click,
                // but that `FlashColour()` call implicitly copies `hoverColour` *at the point of call* into the transform that ends the flash.
                updateAppearance(false);
                return base.OnClick(e);
            }

            protected override bool OnHover(HoverEvent e)
            {
                updateAppearance();

                if (!Enabled.Value)
                    return false;

                return base.OnHover(e);
            }

            protected override void OnHoverLost(HoverLostEvent e)
            {
                updateAppearance();

                if (!Enabled.Value)
                    return;

                base.OnHoverLost(e);
            }

            private void updateAppearance(bool? isInteractable = null)
            {
                isInteractable ??= Enabled.Value && IsHovered;

                HoverColour = isInteractable.Value ? Colour4.White.Opacity(0.1f) : Colour4.Transparent;
                icon.FadeTo(isInteractable.Value ? 1 : 0, transition_duration, Easing.OutQuint);
            }
        }
    }
}
