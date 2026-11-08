using System;

namespace MistakenLab.API.Enums;

/// <summary>
/// Defines the behavior SCP-914 uses when upgrading items and players.
/// </summary>
[Flags]
public enum Scp914Mode
{
    /// <summary>
    /// Upgrades dropped item pickups in the intake booth.
    /// </summary>
    Dropped = 1,

    /// <summary>
    /// Teleports players and upgrades items in their inventory.
    /// </summary>
    Inventory = 2,

    /// <summary>
    /// Upgrades both dropped item pickups and player inventories.
    /// </summary>
    DroppedAndInventory = 3,

    /// <summary>
    /// Upgrades dropped item pickups and teleports players without upgrading their inventory.
    /// </summary>
    DroppedAndPlayerTeleport = 5,

    /// <summary>
    /// Teleports players and upgrades only the item currently held in their hand.
    /// </summary>
    Held = 6,

    /// <summary>
    /// Upgrades dropped item pickups and the item currently held in players' hands.
    /// </summary>
    DroppedAndHeld = 7,
}
