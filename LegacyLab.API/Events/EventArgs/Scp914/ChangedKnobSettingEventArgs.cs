using LegacyLab.API.Enums;

using PlayerWrapper = LegacyLab.API.Features.Wrappers.Player;

namespace LegacyLab.API.Events.EventArgs.Scp914;

/// <summary>
/// Event arguments for after the SCP-914 knob setting has been changed.
/// </summary>
public class ChangedKnobSettingEventArgs : System.EventArgs
{
    public PlayerWrapper Player { get; }

    public Scp914KnobSetting OldKnobSetting { get; }

    public Scp914KnobSetting KnobSetting { get; }

    public ChangedKnobSettingEventArgs(PlayerWrapper player, Scp914KnobSetting oldKnobSetting, Scp914KnobSetting knobSetting)
    {
        Player = player;
        OldKnobSetting = oldKnobSetting;
        KnobSetting = knobSetting;
    }
}
