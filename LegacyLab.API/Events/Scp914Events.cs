using System;

using LegacyLab.API.Events.EventArgs.Scp914;

namespace LegacyLab.API.Events;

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

    public static void OnActivating(ActivatingScp914EventArgs ev) => Activating.InvokeSafely(ev);

    public static void OnActivated(ActivatedScp914EventArgs ev) => Activated.InvokeSafely(ev);

    public static void OnChangingKnobSetting(ChangingKnobSettingEventArgs ev) => ChangingKnobSetting.InvokeSafely(ev);

    public static void OnChangedKnobSetting(ChangedKnobSettingEventArgs ev) => ChangedKnobSetting.InvokeSafely(ev);

    public static void OnUpgrading(UpgradingScp914EventArgs ev) => Upgrading.InvokeSafely(ev);

    public static void OnUpgradingPickup(UpgradingPickupEventArgs ev) => UpgradingPickup.InvokeSafely(ev);

    public static void OnUpgradingPlayer(UpgradingPlayerEventArgs ev) => UpgradingPlayer.InvokeSafely(ev);

    public static void OnUpgradingInventoryItem(UpgradingInventoryItemEventArgs ev) => UpgradingInventoryItem.InvokeSafely(ev);
}
