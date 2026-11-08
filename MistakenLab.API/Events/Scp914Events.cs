using System;

using MistakenLab.API.Events.EventArgs.Scp914;

namespace MistakenLab.API.Events;

/// <summary>
/// Provides static events for SCP-914 interactions and item/player upgrading.
/// </summary>
public class Scp914Events
{
    public static event Action<ActivatingScp914EventArgs> Activating;

    public static event Action<ActivatedScp914EventArgs> Activated;

    public static event Action<ChangingKnobSettingEventArgs> ChangingKnobSetting;

    public static event Action<ChangedKnobSettingEventArgs> ChangedKnobSetting;

    public static event Action<UpgradingScp914EventArgs> Upgrading;

    public static event Action<UpgradingPickupEventArgs> UpgradingPickup;

    public static event Action<UpgradingPlayerEventArgs> UpgradingPlayer;

    public static event Action<UpgradingInventoryItemEventArgs> UpgradingInventoryItem;

    public static void OnActivating(ActivatingScp914EventArgs ev) => Activating?.Invoke(ev);

    public static void OnActivated(ActivatedScp914EventArgs ev) => Activated?.Invoke(ev);

    public static void OnChangingKnobSetting(ChangingKnobSettingEventArgs ev) => ChangingKnobSetting?.Invoke(ev);

    public static void OnChangedKnobSetting(ChangedKnobSettingEventArgs ev) => ChangedKnobSetting?.Invoke(ev);

    public static void OnUpgrading(UpgradingScp914EventArgs ev) => Upgrading?.Invoke(ev);

    public static void OnUpgradingPickup(UpgradingPickupEventArgs ev) => UpgradingPickup?.Invoke(ev);

    public static void OnUpgradingPlayer(UpgradingPlayerEventArgs ev) => UpgradingPlayer?.Invoke(ev);

    public static void OnUpgradingInventoryItem(UpgradingInventoryItemEventArgs ev) => UpgradingInventoryItem?.Invoke(ev);
}
