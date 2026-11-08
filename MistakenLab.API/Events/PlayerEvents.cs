using System;

using MistakenLab.API.Events.EventArgs.Player;

namespace MistakenLab.API.Events;

public class PlayerEvents
{
    public static event Action<PlayerJoinedEventArgs> PlayerJoined;

    public static event Action<PlayerLeftEventArgs> PlayerLeft;

    public static event Action<PlayerBanningEventArgs> PlayerBanning;

    public static event Action<PlayerBannedEventArgs> PlayerBanned;

    public static event Action<PlayerDroppingItemEventArgs> PlayerDroppingItem;

    public static event Action<PlayerPickingUpItemEventArgs> PlayerPickingUpItem;

    public static event Action<PlayerChangingItemEventArgs> PlayerChangingItem;

    public static event Action<PlayerShootingEventArgs> PlayerShooting;

    public static event Action<PlayerReloadingWeaponEventArgs> PlayerReloadingWeapon;

    public static event Action<PlayerUsingItemEventArgs> PlayerUsingItem;

    public static event Action<PlayerUsedItemEventArgs> PlayerUsedItem;

    public static event Action<PlayerCancelledUsingItemEventArgs> PlayerCancelledUsingItem;

    public static event Action<PlayerThrowingItemEventArgs> PlayerThrowingItem;

    public static event Action<PlayerThrownItemEventArgs> PlayerThrownItem;

    public static event Action<PlayerCancelledThrowingItemEventArgs> PlayerCancelledThrowingItem;

    public static event Action<PlayerMutingEventArgs> PlayerMuting;

    public static event Action<PlayerMutedEventArgs> PlayerMuted;

    public static event Action<PlayerUnmutingEventArgs> PlayerUnmuting;

    public static event Action<PlayerUnmutedEventArgs> PlayerUnmuted;

    public static event Action<InteractingDoorEventArgs> InteractingDoor;

    public static event Action<InteractedDoorEventArgs> InteractedDoor;

    public static event Action<PlayerHurtingEventArgs> PlayerHurting;

    public static event Action<PlayerHurtEventArgs> PlayerHurt;

    public static event Action<PlayerDyingEventArgs> PlayerDying;

    public static event Action<PlayerDiedEventArgs> PlayerDied;

    public static event Action<PlayerChangingRoleEventArgs> PlayerChangingRole;

    public static event Action<PlayerChangedRoleEventArgs> PlayerChangedRole;

    public static event Action<PlayerEscapingEventArgs> PlayerEscaping;

    public static event Action<PlayerEscapedEventArgs> PlayerEscaped;

    public static event Action<InteractingElevatorEventArgs> InteractingElevator;

    public static event Action<InteractedElevatorEventArgs> InteractedElevator;

    public static event Action<TriggeringTeslaEventArgs> TriggeringTesla;

    public static event Action<TransmittingPositionEventArgs> TransmittingPosition;

    public static event Action<SyncingPositionEventArgs> SyncingPosition;

    internal static bool HasTransmittingPositionSubscribers => TransmittingPosition != null;

    internal static bool HasSyncingPositionSubscribers => SyncingPosition != null;

    public static void OnPlayerJoined(PlayerJoinedEventArgs ev) => PlayerJoined?.Invoke(ev);

    public static void OnPlayerLeft(PlayerLeftEventArgs ev) => PlayerLeft?.Invoke(ev);

    public static void OnPlayerBanning(PlayerBanningEventArgs ev) => PlayerBanning?.Invoke(ev);

    public static void OnPlayerBanned(PlayerBannedEventArgs ev) => PlayerBanned?.Invoke(ev);

    public static void OnPlayerDroppingItem(PlayerDroppingItemEventArgs ev) => PlayerDroppingItem?.Invoke(ev);

    public static void OnPlayerPickingUpItem(PlayerPickingUpItemEventArgs ev) => PlayerPickingUpItem?.Invoke(ev);

    public static void OnPlayerChangingItem(PlayerChangingItemEventArgs ev) => PlayerChangingItem?.Invoke(ev);

    public static void OnPlayerShooting(PlayerShootingEventArgs ev) => PlayerShooting?.Invoke(ev);

    public static void OnPlayerReloadingWeapon(PlayerReloadingWeaponEventArgs ev) => PlayerReloadingWeapon?.Invoke(ev);

    public static void OnPlayerUsingItem(PlayerUsingItemEventArgs ev) => PlayerUsingItem?.Invoke(ev);

    public static void OnPlayerUsedItem(PlayerUsedItemEventArgs ev) => PlayerUsedItem?.Invoke(ev);

    public static void OnPlayerCancelledUsingItem(PlayerCancelledUsingItemEventArgs ev) => PlayerCancelledUsingItem?.Invoke(ev);

    public static void OnPlayerThrowingItem(PlayerThrowingItemEventArgs ev) => PlayerThrowingItem?.Invoke(ev);

    public static void OnPlayerThrownItem(PlayerThrownItemEventArgs ev) => PlayerThrownItem?.Invoke(ev);

    public static void OnPlayerCancelledThrowingItem(PlayerCancelledThrowingItemEventArgs ev) => PlayerCancelledThrowingItem?.Invoke(ev);

    public static void OnPlayerMuting(PlayerMutingEventArgs ev) => PlayerMuting?.Invoke(ev);

    public static void OnPlayerMuted(PlayerMutedEventArgs ev) => PlayerMuted?.Invoke(ev);

    public static void OnPlayerUnmuting(PlayerUnmutingEventArgs ev) => PlayerUnmuting?.Invoke(ev);

    public static void OnPlayerUnmuted(PlayerUnmutedEventArgs ev) => PlayerUnmuted?.Invoke(ev);

    public static void OnInteractingDoor(InteractingDoorEventArgs ev) => InteractingDoor?.Invoke(ev);

    public static void OnInteractedDoor(InteractedDoorEventArgs ev) => InteractedDoor?.Invoke(ev);

    public static void OnPlayerHurting(PlayerHurtingEventArgs ev) => PlayerHurting?.Invoke(ev);

    public static void OnPlayerHurt(PlayerHurtEventArgs ev) => PlayerHurt?.Invoke(ev);

    public static void OnPlayerDying(PlayerDyingEventArgs ev) => PlayerDying?.Invoke(ev);

    public static void OnPlayerDied(PlayerDiedEventArgs ev) => PlayerDied?.Invoke(ev);

    public static void OnPlayerChangingRole(PlayerChangingRoleEventArgs ev) => PlayerChangingRole?.Invoke(ev);

    public static void OnPlayerChangedRole(PlayerChangedRoleEventArgs ev) => PlayerChangedRole?.Invoke(ev);

    public static void OnPlayerEscaping(PlayerEscapingEventArgs ev) => PlayerEscaping?.Invoke(ev);

    public static void OnPlayerEscaped(PlayerEscapedEventArgs ev) => PlayerEscaped?.Invoke(ev);

    public static void OnInteractingElevator(InteractingElevatorEventArgs ev) => InteractingElevator?.Invoke(ev);

    public static void OnInteractedElevator(InteractedElevatorEventArgs ev) => InteractedElevator?.Invoke(ev);

    public static void OnTriggeringTesla(TriggeringTeslaEventArgs ev) => TriggeringTesla?.Invoke(ev);

    public static void OnTransmittingPosition(TransmittingPositionEventArgs ev) => TransmittingPosition?.Invoke(ev);

    public static void OnSyncingPosition(SyncingPositionEventArgs ev) => SyncingPosition?.Invoke(ev);
}
