using PlayerWrapper = LegacyLab.API.Features.Wrappers.Player;
using RoomWrapper = LegacyLab.API.Features.Wrappers.Room;

namespace LegacyLab.API.Events.EventArgs.Scp;

/// <summary>
/// Raised when SCP-079 starts talking through a room speaker. Available on v8-v11.
/// </summary>
/// <remarks>
/// Raised after the game's checks (enough energy, the room has a speaker). Cancelling keeps SCP-079 silent and no
/// energy is spent. v12+: SCP-079 talks through the nearest speaker without a server request, so the event does not
/// exist there.
/// </remarks>
public class Scp079UsingSpeakerEventArgs
{
    public Scp079UsingSpeakerEventArgs(PlayerWrapper scp079, RoomWrapper room)
    {
        Scp079 = scp079;
        Room = room;
    }

    /// <summary>
    /// Gets the SCP-079 player.
    /// </summary>
    public PlayerWrapper Scp079 { get; }

    /// <summary>
    /// Gets the room of the speaker, or <see langword="null"/> when it cannot be resolved.
    /// </summary>
    public RoomWrapper Room { get; }

    public bool IsAllowed { get; set; } = true;
}
