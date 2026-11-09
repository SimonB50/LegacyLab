using LegacyLab.API.Enums;

using PlayerWrapper = LegacyLab.API.Features.Wrappers.Player;

namespace LegacyLab.API.Events.EventArgs.Scp914;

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
