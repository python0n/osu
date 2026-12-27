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
    /// Says who can join the room: everybody, or only players of lazer.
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

            room.PropertyChanged += onRoomPropertyChanged;
            updateShared();
        }

        private void onRoomPropertyChanged(object? sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(Room.Shared))
                updateShared();
        }

        private void updateShared()
        {
            Pill.Background.Colour = room.Shared ? colours.Pink3.Darken(0.3f) : colours.Gray5;
            TextFlow.Text = room.Shared ? "Stable + Lazer" : "Only TSG Lazer";
        }

        protected override void Dispose(bool isDisposing)
        {
            base.Dispose(isDisposing);
            room.PropertyChanged -= onRoomPropertyChanged;
        }
    }
}
