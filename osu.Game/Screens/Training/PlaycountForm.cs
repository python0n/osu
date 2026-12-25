// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using osu.Framework.Allocation;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Containers;
using osu.Framework.Localisation;
using osu.Game.Graphics;
using osu.Game.Graphics.Containers;
using osu.Game.Graphics.Sprites;
using osu.Game.Graphics.UserInterface;
using osu.Game.Graphics.UserInterfaceV2;
using osu.Game.Localisation;
using osu.Game.Overlays;
using osuTK;

namespace osu.Game.Screens.Training
{
    /// <summary>
    /// The playcount on the official server, typed in month by month from the first one of playing until now.
    /// </summary>
    public partial class PlaycountForm : CompositeDrawable
    {
        /// <summary>Called with the filled months, such as 2026-12.</summary>
        public Action<Dictionary<string, int>>? Save;

        private const int first_year = 2007;
        private const float label_width = 52;

        // kept as typed, also for months which are not shown after the first one is changed
        private readonly Dictionary<string, string> typed = new Dictionary<string, string>();

        private readonly DateTime today = DateTime.Now;

        private OsuDropdown<int> year = null!;
        private MonthDropdown month = null!;
        private FillFlowContainer table = null!;
        private OsuTextFlowContainer status = null!;
        private RoundedButton button = null!;
        private bool filled;

        public PlaycountForm()
        {
            RelativeSizeAxes = Axes.X;
            AutoSizeAxes = Axes.Y;
        }

        [BackgroundDependencyLoader]
        private void load(OverlayColourProvider colours)
        {
            InternalChild = new FillFlowContainer
            {
                RelativeSizeAxes = Axes.X,
                AutoSizeAxes = Axes.Y,
                Direction = FillDirection.Vertical,
                Spacing = new Vector2(10),
                Children = new Drawable[]
                {
                    new FillFlowContainer
                    {
                        RelativeSizeAxes = Axes.X,
                        AutoSizeAxes = Axes.Y,
                        Direction = FillDirection.Horizontal,
                        Spacing = new Vector2(10),
                        Children = new Drawable[]
                        {
                            new OsuSpriteText { Text = TsgText.Of(@"I play since"), Font = OsuFont.Default.With(size: 16), Margin = new MarginPadding { Top = 10 } },
                            month = new MonthDropdown { Width = 160, Items = Enumerable.Range(1, 12) },
                            year = new OsuDropdown<int> { Width = 110, Items = Enumerable.Range(first_year, today.Year - first_year + 1).Reverse() },
                        }
                    },
                    table = new TabbableFlow
                    {
                        RelativeSizeAxes = Axes.X,
                        AutoSizeAxes = Axes.Y,
                        Direction = FillDirection.Vertical,
                        Spacing = new Vector2(4),
                    },
                    button = new RoundedButton { Width = 260, Text = TsgText.Of(@"Save playcount"), Action = save },
                    status = new OsuTextFlowContainer(t => t.Font = OsuFont.Default.With(size: 15))
                    {
                        RelativeSizeAxes = Axes.X,
                        AutoSizeAxes = Axes.Y,
                        Colour = colours.Content2,
                    },
                }
            };

            year.Current.Value = today.Year;
            month.Current.Value = 1;
        }

        protected override void LoadComplete()
        {
            base.LoadComplete();

            year.Current.BindValueChanged(_ => updateTable());
            month.Current.BindValueChanged(_ => updateTable(), true);
        }

        /// <summary>Shows what the server knows, unless something is already being typed.</summary>
        public void Fill(IReadOnlyDictionary<string, int> plays)
        {
            if (filled) return;

            filled = true;
            if (plays.Count == 0) return;

            foreach (var play in plays)
                typed[play.Key] = play.Value.ToString(CultureInfo.InvariantCulture);

            string first = plays.Keys.Min(StringComparer.Ordinal)!;
            year.Current.Value = int.Parse(first[..4], CultureInfo.InvariantCulture);
            month.Current.Value = int.Parse(first[5..], CultureInfo.InvariantCulture);
            updateTable();
        }

        public void ShowStatus(LocalisableString text) => status.Text = text;

        private static string key(int year, int month) => $@"{year:0000}-{month:00}";

        private bool shown(int y, int m) => (y > year.Current.Value || m >= month.Current.Value) && (y < today.Year || m <= today.Month);

        private void updateTable()
        {
            table.Clear();
            table.Add(createRow(string.Empty, m => new OsuSpriteText
            {
                Text = LocalisableString.Format(@"{0:MMM}", new DateTime(2026, m, 1)),
                Font = OsuFont.Default.With(size: 13),
                Anchor = Anchor.Centre,
                Origin = Anchor.Centre,
            }));

            for (int y = year.Current.Value; y <= today.Year; y++)
            {
                int current = y;
                table.Add(createRow(y.ToString(CultureInfo.InvariantCulture), m => shown(current, m) ? createBox(key(current, m)) : Empty()));
            }
        }

        private Drawable createRow(string label, Func<int, Drawable> content) => new GridContainer
        {
            RelativeSizeAxes = Axes.X,
            Height = label.Length == 0 ? 16 : 32,
            ColumnDimensions = Enumerable.Range(0, 13).Select(i => i == 0 ? new Dimension(GridSizeMode.Absolute, label_width) : new Dimension()).ToArray(),
            Content = new[]
            {
                Enumerable.Range(1, 12).Select(m => (Drawable)new Container
                {
                    RelativeSizeAxes = Axes.Both,
                    Padding = new MarginPadding { Right = 4 },
                    Child = content(m),
                }).Prepend(new OsuSpriteText
                {
                    Text = label,
                    Font = OsuFont.Default.With(size: 16, weight: FontWeight.Bold),
                    Anchor = Anchor.CentreLeft,
                    Origin = Anchor.CentreLeft,
                }).ToArray(),
            },
        };

        private Drawable createBox(string month)
        {
            var box = new PlaysBox
            {
                RelativeSizeAxes = Axes.X,
                Height = 32,
                LengthLimit = 6,
                CommitOnFocusLost = true,
                TabbableContentContainer = table,
                Text = typed.GetValueOrDefault(month, string.Empty),
            };
            box.Current.BindValueChanged(text =>
            {
                filled = true;
                typed[month] = text.NewValue;
            });
            return box;
        }

        private void save()
        {
            var plays = new Dictionary<string, int>();

            for (int y = year.Current.Value; y <= today.Year; y++)
            {
                for (int m = 1; m <= 12; m++)
                {
                    if (shown(y, m) && int.TryParse(typed.GetValueOrDefault(key(y, m)), NumberStyles.None, CultureInfo.InvariantCulture, out int amount) && amount <= 200_000)
                        plays[key(y, m)] = amount;
                }
            }

            ShowStatus(TsgText.Of(@"Saving..."));
            Save?.Invoke(plays);
        }

        private partial class TabbableFlow : FillFlowContainer, ITabbableContainer
        {
            public bool CanBeTabbedTo => false;
        }

        private partial class PlaysBox : OsuNumberBox
        {
            protected override float LeftRightPadding => 8;

            public PlaysBox()
            {
                FontSize = 15;
                CornerRadius = 4;
            }
        }

        private partial class MonthDropdown : OsuDropdown<int>
        {
            protected override LocalisableString GenerateItemText(int item) => LocalisableString.Format(@"{0:MMMM}", new DateTime(2026, item, 1));
        }
    }
}
