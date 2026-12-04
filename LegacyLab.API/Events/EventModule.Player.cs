using LegacyLab.API.Events.EventArgs.Player;

namespace LegacyLab.API.Events;

public partial class EventModule
{
    public virtual void OnPlayerJoined(PlayerJoinedEventArgs ev)
    {
    }

    public virtual void OnPlayerLeft(PlayerLeftEventArgs ev)
    {
    }

    public virtual void OnPlayerBanning(PlayerBanningEventArgs ev)
    {
    }

    public virtual void OnPlayerBanned(PlayerBannedEventArgs ev)
    {
    }

    public virtual void OnPlayerKicking(PlayerKickingEventArgs ev)
    {
    }

    public virtual void OnPlayerKicked(PlayerKickedEventArgs ev)
    {
    }

    public virtual void OnPlayerPreAuthenticating(PlayerPreAuthenticatingEventArgs ev)
    {
    }

    public virtual void OnPlayerCheckingReservedSlot(PlayerCheckingReservedSlotEventArgs ev)
    {
    }

    public virtual void OnPlayerReporting(PlayerReportingEventArgs ev)
    {
    }

#if !SERVER_IS_5
    public virtual void OnPlayerGroupChanging(PlayerGroupChangingEventArgs ev)
    {
    }

    public virtual void OnPlayerGroupChanged(PlayerGroupChangedEventArgs ev)
    {
    }
#endif

    public virtual void OnPlayerDroppingItem(PlayerDroppingItemEventArgs ev)
    {
    }

    public virtual void OnPlayerPickingUpItem(PlayerPickingUpItemEventArgs ev)
    {
    }

    public virtual void OnPlayerChangingItem(PlayerChangingItemEventArgs ev)
    {
    }

    public virtual void OnPlayerShooting(PlayerShootingEventArgs ev)
    {
    }

    public virtual void OnPlayerReloadingWeapon(PlayerReloadingWeaponEventArgs ev)
    {
    }

    public virtual void OnPlayerUsingItem(PlayerUsingItemEventArgs ev)
    {
    }

    public virtual void OnPlayerUsedItem(PlayerUsedItemEventArgs ev)
    {
    }

    public virtual void OnPlayerCancelledUsingItem(PlayerCancelledUsingItemEventArgs ev)
    {
    }

    public virtual void OnPlayerUsingCoin(PlayerUsingCoinEventArgs ev)
    {
    }

    public virtual void OnPlayerUsedCoin(PlayerUsedCoinEventArgs ev)
    {
    }

    public virtual void OnPlayerThrowingItem(PlayerThrowingItemEventArgs ev)
    {
    }

    public virtual void OnPlayerThrownItem(PlayerThrownItemEventArgs ev)
    {
    }

    public virtual void OnPlayerCancelledThrowingItem(PlayerCancelledThrowingItemEventArgs ev)
    {
    }

    public virtual void OnPlayerMuting(PlayerMutingEventArgs ev)
    {
    }

    public virtual void OnPlayerMuted(PlayerMutedEventArgs ev)
    {
    }

    public virtual void OnPlayerUnmuting(PlayerUnmutingEventArgs ev)
    {
    }

    public virtual void OnPlayerUnmuted(PlayerUnmutedEventArgs ev)
    {
    }

    public virtual void OnInteractingDoor(InteractingDoorEventArgs ev)
    {
    }

    public virtual void OnInteractedDoor(InteractedDoorEventArgs ev)
    {
    }

    public virtual void OnPlayerHurting(PlayerHurtingEventArgs ev)
    {
    }

    public virtual void OnPlayerHurt(PlayerHurtEventArgs ev)
    {
    }

    public virtual void OnPlayerDying(PlayerDyingEventArgs ev)
    {
    }

    public virtual void OnPlayerDied(PlayerDiedEventArgs ev)
    {
    }

    public virtual void OnPlayerChangingRole(PlayerChangingRoleEventArgs ev)
    {
    }

    public virtual void OnPlayerChangedRole(PlayerChangedRoleEventArgs ev)
    {
    }

    public virtual void OnPlayerEscaping(PlayerEscapingEventArgs ev)
    {
    }

    public virtual void OnPlayerEscaped(PlayerEscapedEventArgs ev)
    {
    }

    public virtual void OnInteractingElevator(InteractingElevatorEventArgs ev)
    {
    }

    public virtual void OnInteractedElevator(InteractedElevatorEventArgs ev)
    {
    }

    public virtual void OnTriggeringTesla(TriggeringTeslaEventArgs ev)
    {
    }

    public virtual void OnTransmittingPosition(TransmittingPositionEventArgs ev)
    {
    }

    public virtual void OnSyncingPosition(SyncingPositionEventArgs ev)
    {
    }

    public virtual void OnPlayerConsoleCommandExecuting(PlayerConsoleCommandExecutingEventArgs ev)
    {
    }

    public virtual void OnPlayerSpawning(PlayerSpawningEventArgs ev)
    {
    }

    public virtual void OnPlayerChangedSpectatedPlayer(PlayerChangedSpectatedPlayerEventArgs ev)
    {
    }

    public virtual void OnPlayerHandcuffing(PlayerHandcuffingEventArgs ev)
    {
    }

    public virtual void OnPlayerUncuffing(PlayerUncuffingEventArgs ev)
    {
    }

    public virtual void OnPlayerSpawningRagdoll(PlayerSpawningRagdollEventArgs ev)
    {
    }

    public virtual void OnPlayerFlashed(PlayerFlashedEventArgs ev)
    {
    }

    public virtual void OnInteractingLocker(PlayerInteractingLockerEventArgs ev)
    {
    }

    public virtual void OnInteractingGenerator(PlayerInteractingGeneratorEventArgs ev)
    {
    }

    public virtual void OnEnteringPocketDimension(PlayerEnteringPocketDimensionEventArgs ev)
    {
    }

    public virtual void OnEscapingPocketDimension(PlayerEscapingPocketDimensionEventArgs ev)
    {
    }

    public virtual void OnFailingEscapePocketDimension(PlayerFailingEscapePocketDimensionEventArgs ev)
    {
    }
}
