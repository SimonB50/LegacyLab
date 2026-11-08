using MistakenLab.API.Enums;

using PlayerWrapper = MistakenLab.API.Features.Wrappers.Player;

namespace MistakenLab.API.Events.EventArgs.Scp914;

/// <summary>
/// Event arguments for when a player is activating SCP-914.
/// </summary>
public class ActivatingScp914EventArgs : System.EventArgs
{
    public PlayerWrapper Player { get; }

    public Scp914KnobSetting KnobSetting { get; set; }

    public bool IsAllowed { get; set; }

    public ActivatingScp914EventArgs(PlayerWrapper player, Scp914KnobSetting knobSetting, bool isAllowed = true)
    {
        Player = player;
        KnobSetting = knobSetting;
        IsAllowed = isAllowed;
    }
}
