// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System.ComponentModel;
using osu.Framework.Allocation;
using osu.Framework.Extensions.Color4Extensions;
using osu.Game.Graphics;
using osu.Game.Online.Rooms;

namespace osu.Game.Screens.OnlinePlay.Lounge.Components
{
    /// <summary>
    /// Marks rooms which have, or can have, players of osu!(stable) in them.
    /// </summary>
    public partial class SharedRoomPill : OnlinePlayPill
    {
        private readonly Room room;

        public SharedRoomPill(Room room)
        {
            this.room = room;
        }

        [Resolved]
        private OsuColour colours { get; set; } = null!;

        protected override void LoadComplete()
        {
            base.LoadComplete();

            Pill.Background.Alpha = 1;
            Pill.Background.Colour = colours.Pink3.Darken(0.3f);
            TextFlow.Text = "Stable + Lazer";

            room.PropertyChanged += onRoomPropertyChanged;
            updateShared();
        }

        private void onRoomPropertyChanged(object? sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(Room.Shared))
                updateShared();
        }

        private void updateShared() => Alpha = room.Shared ? 1 : 0;

        protected override void Dispose(bool isDisposing)
        {
            base.Dispose(isDisposing);
            room.PropertyChanged -= onRoomPropertyChanged;
        }
    }
}
