using LegacyLab.API.Enums;

using PlayerWrapper = LegacyLab.API.Features.Wrappers.Player;

namespace LegacyLab.API.Events.EventArgs.Scp914;

/// <summary>
/// Event arguments for after SCP-914 has been activated.
/// </summary>
public class ActivatedScp914EventArgs : System.EventArgs
{
    public PlayerWrapper Player { get; }

    public Scp914KnobSetting KnobSetting { get; }

    public ActivatedScp914EventArgs(PlayerWrapper player, Scp914KnobSetting knobSetting)
    {
        Player = player;
        KnobSetting = knobSetting;
    }
}
