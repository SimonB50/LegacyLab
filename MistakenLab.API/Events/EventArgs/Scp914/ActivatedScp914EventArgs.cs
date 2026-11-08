using MistakenLab.API.Enums;

using PlayerWrapper = MistakenLab.API.Features.Wrappers.Player;

namespace MistakenLab.API.Events.EventArgs.Scp914;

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
