using MistakenLab.API.Events.EventArgs.Scp914;

namespace MistakenLab.API.Events;

public partial class EventModule
{
    public virtual void OnActivatingScp914(ActivatingScp914EventArgs ev)
    {
    }

    public virtual void OnActivatedScp914(ActivatedScp914EventArgs ev)
    {
    }

    public virtual void OnChangingKnobSetting(ChangingKnobSettingEventArgs ev)
    {
    }

    public virtual void OnChangedKnobSetting(ChangedKnobSettingEventArgs ev)
    {
    }

    public virtual void OnUpgradingScp914(UpgradingScp914EventArgs ev)
    {
    }

    public virtual void OnUpgradingPickup(UpgradingPickupEventArgs ev)
    {
    }

    public virtual void OnUpgradingPlayer(UpgradingPlayerEventArgs ev)
    {
    }

    public virtual void OnUpgradingInventoryItem(UpgradingInventoryItemEventArgs ev)
    {
    }
}
