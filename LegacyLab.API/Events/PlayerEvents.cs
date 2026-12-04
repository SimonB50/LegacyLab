using System;

using LegacyLab.API.Events.EventArgs.Player;
using LegacyLab.API.Features;

namespace LegacyLab.API.Events;

public class PlayerEvents
{
    public static event Action<PlayerJoinedEventArgs> PlayerJoined;

    public static event Action<PlayerLeftEventArgs> PlayerLeft;

    public static event Action<PlayerBanningEventArgs> PlayerBanning;

    public static event Action<PlayerBannedEventArgs> PlayerBanned;

    public static event Action<PlayerKickingEventArgs> PlayerKicking;

    public static event Action<PlayerKickedEventArgs> PlayerKicked;

    [SupportedVersions(9)]
    public static event Action<PlayerPreAuthenticatingEventArgs> PlayerPreAuthenticating;

    [SupportedVersions(7)]
    public static event Action<PlayerCheckingReservedSlotEventArgs> PlayerCheckingReservedSlot;

    [SupportedVersions(8)]
    public static event Action<PlayerReportingEventArgs> PlayerReporting;

#if !SERVER_IS_5
    [SupportedVersions(6)]
    public static event Action<PlayerGroupChangingEventArgs> PlayerGroupChanging;

    [SupportedVersions(6)]
    public static event Action<PlayerGroupChangedEventArgs> PlayerGroupChanged;
#endif

    public static event Action<PlayerDroppingItemEventArgs> PlayerDroppingItem;

    public static event Action<PlayerPickingUpItemEventArgs> PlayerPickingUpItem;

    public static event Action<PlayerChangingItemEventArgs> PlayerChangingItem;

    public static event Action<PlayerShootingEventArgs> PlayerShooting;

    public static event Action<PlayerReloadingWeaponEventArgs> PlayerReloadingWeapon;

    public static event Action<PlayerUsingItemEventArgs> PlayerUsingItem;

    public static event Action<PlayerUsedItemEventArgs> PlayerUsedItem;

    [SupportedVersions(9)]
    public static event Action<PlayerCancelledUsingItemEventArgs> PlayerCancelledUsingItem;

    [SupportedVersions(11)]
    public static event Action<PlayerUsingCoinEventArgs> PlayerUsingCoin;

    [SupportedVersions(11)]
    public static event Action<PlayerUsedCoinEventArgs> PlayerUsedCoin;

    public static event Action<PlayerThrowingItemEventArgs> PlayerThrowingItem;

    public static event Action<PlayerThrownItemEventArgs> PlayerThrownItem;

    [SupportedVersions(11)]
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

    [SupportedVersions(5, Except = new[] { 6 })]

    public static event Action<TriggeringTeslaEventArgs> TriggeringTesla;

    public static event Action<TransmittingPositionEventArgs> TransmittingPosition;

    public static event Action<SyncingPositionEventArgs> SyncingPosition;

    [SupportedVersions(8)]
    public static event Action<PlayerConsoleCommandExecutingEventArgs> PlayerConsoleCommandExecuting;

    [SupportedVersions(6)]
    public static event Action<PlayerSpawningEventArgs> PlayerSpawning;

    [SupportedVersions(11)]
    public static event Action<PlayerChangedSpectatedPlayerEventArgs> PlayerChangedSpectatedPlayer;

    public static event Action<PlayerHandcuffingEventArgs> PlayerHandcuffing;

    public static event Action<PlayerUncuffingEventArgs> PlayerUncuffing;

    public static event Action<PlayerSpawningRagdollEventArgs> PlayerSpawningRagdoll;

    [SupportedVersions(11)]
    public static event Action<PlayerFlashedEventArgs> PlayerFlashed;

    public static event Action<PlayerInteractingLockerEventArgs> InteractingLocker;

    [SupportedVersions(8)]
    public static event Action<PlayerInteractingGeneratorEventArgs> InteractingGenerator;

    public static event Action<PlayerEnteringPocketDimensionEventArgs> EnteringPocketDimension;

    [SupportedVersions(6)]
    public static event Action<PlayerEscapingPocketDimensionEventArgs> EscapingPocketDimension;

    [SupportedVersions(6)]
    public static event Action<PlayerFailingEscapePocketDimensionEventArgs> FailingEscapePocketDimension;

    internal static bool HasTransmittingPositionSubscribers => TransmittingPosition != null;

    internal static bool HasSyncingPositionSubscribers => SyncingPosition != null;

    public static void OnPlayerJoined(PlayerJoinedEventArgs ev) => PlayerJoined.InvokeSafely(ev);

    public static void OnPlayerLeft(PlayerLeftEventArgs ev) => PlayerLeft.InvokeSafely(ev);

    public static void OnPlayerBanning(PlayerBanningEventArgs ev) => PlayerBanning.InvokeSafely(ev);

    public static void OnPlayerBanned(PlayerBannedEventArgs ev) => PlayerBanned.InvokeSafely(ev);

    public static void OnPlayerKicking(PlayerKickingEventArgs ev) => PlayerKicking.InvokeSafely(ev);

    public static void OnPlayerKicked(PlayerKickedEventArgs ev) => PlayerKicked.InvokeSafely(ev);

    public static void OnPlayerPreAuthenticating(PlayerPreAuthenticatingEventArgs ev) => PlayerPreAuthenticating.InvokeSafely(ev);

    internal static bool HasPreAuthenticatingSubscribers => PlayerPreAuthenticating != null;

    public static void OnPlayerCheckingReservedSlot(PlayerCheckingReservedSlotEventArgs ev) => PlayerCheckingReservedSlot.InvokeSafely(ev);

    public static void OnPlayerReporting(PlayerReportingEventArgs ev) => PlayerReporting.InvokeSafely(ev);

#if !SERVER_IS_5
    public static void OnPlayerGroupChanging(PlayerGroupChangingEventArgs ev) => PlayerGroupChanging.InvokeSafely(ev);

    public static void OnPlayerGroupChanged(PlayerGroupChangedEventArgs ev) => PlayerGroupChanged.InvokeSafely(ev);
#endif

    public static void OnPlayerDroppingItem(PlayerDroppingItemEventArgs ev) => PlayerDroppingItem.InvokeSafely(ev);

    public static void OnPlayerPickingUpItem(PlayerPickingUpItemEventArgs ev) => PlayerPickingUpItem.InvokeSafely(ev);

    public static void OnPlayerChangingItem(PlayerChangingItemEventArgs ev) => PlayerChangingItem.InvokeSafely(ev);

    public static void OnPlayerShooting(PlayerShootingEventArgs ev) => PlayerShooting.InvokeSafely(ev);

    public static void OnPlayerReloadingWeapon(PlayerReloadingWeaponEventArgs ev) => PlayerReloadingWeapon.InvokeSafely(ev);

    public static void OnPlayerUsingItem(PlayerUsingItemEventArgs ev) => PlayerUsingItem.InvokeSafely(ev);

    public static void OnPlayerUsedItem(PlayerUsedItemEventArgs ev) => PlayerUsedItem.InvokeSafely(ev);

    public static void OnPlayerCancelledUsingItem(PlayerCancelledUsingItemEventArgs ev) => PlayerCancelledUsingItem.InvokeSafely(ev);

    public static void OnPlayerUsingCoin(PlayerUsingCoinEventArgs ev) => PlayerUsingCoin.InvokeSafely(ev);

    public static void OnPlayerUsedCoin(PlayerUsedCoinEventArgs ev) => PlayerUsedCoin.InvokeSafely(ev);

    public static void OnPlayerThrowingItem(PlayerThrowingItemEventArgs ev) => PlayerThrowingItem.InvokeSafely(ev);

    public static void OnPlayerThrownItem(PlayerThrownItemEventArgs ev) => PlayerThrownItem.InvokeSafely(ev);

    public static void OnPlayerCancelledThrowingItem(PlayerCancelledThrowingItemEventArgs ev) => PlayerCancelledThrowingItem.InvokeSafely(ev);

    public static void OnPlayerMuting(PlayerMutingEventArgs ev) => PlayerMuting.InvokeSafely(ev);

    public static void OnPlayerMuted(PlayerMutedEventArgs ev) => PlayerMuted.InvokeSafely(ev);

    public static void OnPlayerUnmuting(PlayerUnmutingEventArgs ev) => PlayerUnmuting.InvokeSafely(ev);

    public static void OnPlayerUnmuted(PlayerUnmutedEventArgs ev) => PlayerUnmuted.InvokeSafely(ev);

    public static void OnInteractingDoor(InteractingDoorEventArgs ev) => InteractingDoor.InvokeSafely(ev);

    public static void OnInteractedDoor(InteractedDoorEventArgs ev) => InteractedDoor.InvokeSafely(ev);

    public static void OnPlayerHurting(PlayerHurtingEventArgs ev) => PlayerHurting.InvokeSafely(ev);

    public static void OnPlayerHurt(PlayerHurtEventArgs ev) => PlayerHurt.InvokeSafely(ev);

    public static void OnPlayerDying(PlayerDyingEventArgs ev) => PlayerDying.InvokeSafely(ev);

    public static void OnPlayerDied(PlayerDiedEventArgs ev) => PlayerDied.InvokeSafely(ev);

    public static void OnPlayerChangingRole(PlayerChangingRoleEventArgs ev) => PlayerChangingRole.InvokeSafely(ev);

    public static void OnPlayerChangedRole(PlayerChangedRoleEventArgs ev) => PlayerChangedRole.InvokeSafely(ev);

    public static void OnPlayerEscaping(PlayerEscapingEventArgs ev) => PlayerEscaping.InvokeSafely(ev);

    public static void OnPlayerEscaped(PlayerEscapedEventArgs ev) => PlayerEscaped.InvokeSafely(ev);

    public static void OnInteractingElevator(InteractingElevatorEventArgs ev) => InteractingElevator.InvokeSafely(ev);

    public static void OnInteractedElevator(InteractedElevatorEventArgs ev) => InteractedElevator.InvokeSafely(ev);

    public static void OnTriggeringTesla(TriggeringTeslaEventArgs ev) => TriggeringTesla.InvokeSafely(ev);

    public static void OnTransmittingPosition(TransmittingPositionEventArgs ev) => TransmittingPosition.InvokeSafely(ev);

    public static void OnSyncingPosition(SyncingPositionEventArgs ev) => SyncingPosition.InvokeSafely(ev);

    public static void OnPlayerConsoleCommandExecuting(PlayerConsoleCommandExecutingEventArgs ev) => PlayerConsoleCommandExecuting.InvokeSafely(ev);

    public static void OnPlayerSpawning(PlayerSpawningEventArgs ev) => PlayerSpawning.InvokeSafely(ev);

    public static void OnPlayerChangedSpectatedPlayer(PlayerChangedSpectatedPlayerEventArgs ev) => PlayerChangedSpectatedPlayer.InvokeSafely(ev);

    public static void OnPlayerHandcuffing(PlayerHandcuffingEventArgs ev) => PlayerHandcuffing.InvokeSafely(ev);

    public static void OnPlayerUncuffing(PlayerUncuffingEventArgs ev) => PlayerUncuffing.InvokeSafely(ev);

    public static void OnPlayerSpawningRagdoll(PlayerSpawningRagdollEventArgs ev) => PlayerSpawningRagdoll.InvokeSafely(ev);

    public static void OnPlayerFlashed(PlayerFlashedEventArgs ev) => PlayerFlashed.InvokeSafely(ev);

    public static void OnInteractingLocker(PlayerInteractingLockerEventArgs ev) => InteractingLocker.InvokeSafely(ev);

    public static void OnInteractingGenerator(PlayerInteractingGeneratorEventArgs ev) => InteractingGenerator.InvokeSafely(ev);

    public static void OnEnteringPocketDimension(PlayerEnteringPocketDimensionEventArgs ev) => EnteringPocketDimension.InvokeSafely(ev);

    public static void OnEscapingPocketDimension(PlayerEscapingPocketDimensionEventArgs ev) => EscapingPocketDimension.InvokeSafely(ev);

    public static void OnFailingEscapePocketDimension(PlayerFailingEscapePocketDimensionEventArgs ev) => FailingEscapePocketDimension.InvokeSafely(ev);
}
