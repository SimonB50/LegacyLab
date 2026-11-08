using MistakenLab.API.Enums;

using PlayerWrapper = MistakenLab.API.Features.Wrappers.Player;

namespace MistakenLab.API.Events.EventArgs.Scp914;

/// <summary>
/// Event arguments for when a player is changing the SCP-914 knob setting.
/// </summary>
public class ChangingKnobSettingEventArgs : System.EventArgs
{
    public PlayerWrapper Player { get; }

    public Scp914KnobSetting OldKnobSetting { get; }

    public Scp914KnobSetting KnobSetting { get; set; }

    public bool IsAllowed { get; set; }

    public ChangingKnobSettingEventArgs(PlayerWrapper player, Scp914KnobSetting oldKnobSetting, Scp914KnobSetting knobSetting, bool isAllowed = true)
    {
        Player = player;
        OldKnobSetting = oldKnobSetting;
        KnobSetting = knobSetting;
        IsAllowed = isAllowed;
    }
}
