using System;
using System.Collections.Generic;

using HarmonyLib;

#if SERVER_GE_11
using InventorySystem;
using InventorySystem.Items;
using InventorySystem.Items.Armor;
using InventorySystem.Items.Pickups;
using Scp914.Processors;
#endif

#if SERVER_GE_14
using LabApi.Events.Arguments.Scp914Events;

using LabScp914Events = LabApi.Events.Handlers.Scp914Events;
#endif

using LegacyLab.API.Enums;
using LegacyLab.API.Events.EventArgs.Scp914;
using UnityEngine;

#if SERVER_LE_8
using UnityEngine.Networking;
#elif SERVER_GE_9
using Mirror;
#endif

using ItemWrapper = LegacyLab.API.Features.Wrappers.Item;
using PickupWrapper = LegacyLab.API.Features.Wrappers.Pickup;
using PlayerWrapper = LegacyLab.API.Features.Wrappers.Player;
using Scp914Wrapper = LegacyLab.API.Features.Wrappers.Scp914;

namespace LegacyLab.API.Events.Patches.Scp914;

#if SERVER_LE_8
[HarmonyPatch(typeof(global::Scp914), nameof(global::Scp914.UpgradeItems))]
public static class UpgradingScp914Patch
{
    public static bool Prefix(global::Scp914 __instance)
    {
        if (!NetworkServer.active || __instance == null || __instance.intake_obj == null || __instance.output_obj == null)
        {
            return false;
        }

        List<PlayerWrapper> players = Scp914Wrapper.GetPlayersInIntake();
        List<PickupWrapper> pickups = Scp914Wrapper.GetPickupsInIntake();
        Vector3 moveVector = __instance.output_obj.position - __instance.intake_obj.position;
        Scp914Mode mode = Scp914Wrapper.ConfigMode;
        Scp914KnobSetting setting = (Scp914KnobSetting)Mathf.Clamp(__instance.knobStatus, 0, 4);

        var upgradingEv = new UpgradingScp914EventArgs(players, pickups, moveVector, mode, setting);
        Scp914Events.OnUpgrading(upgradingEv);
        if (!upgradingEv.IsAllowed)
        {
            return false;
        }

        moveVector = upgradingEv.MoveVector;
        mode = upgradingEv.Mode;
        setting = upgradingEv.KnobSetting;

        bool upgradeDropped = (mode & Scp914Mode.Dropped) == Scp914Mode.Dropped;
        bool teleportPlayers = (mode & Scp914Mode.DroppedAndPlayerTeleport) == Scp914Mode.DroppedAndPlayerTeleport ||
                               (mode & Scp914Mode.Inventory) == Scp914Mode.Inventory;
        bool upgradeInventory = (mode & Scp914Mode.Inventory) == Scp914Mode.Inventory;
        bool heldOnly = upgradeInventory && (mode & Scp914Mode.Held) == Scp914Mode.Held;

        if (upgradeDropped && upgradingEv.Pickups != null)
        {
            for (int i = 0; i < upgradingEv.Pickups.Count; i++)
            {
                PickupWrapper pickup = upgradingEv.Pickups[i];
                if (pickup?.Base == null)
                {
                    continue;
                }

#if SERVER_LE_6
                Vector3 outPos = pickup.Position + moveVector;
#else
                Vector3 outPos = pickup.Position + moveVector + Vector3.up;
#endif
                Enums.ItemType defaultOut = Scp914Wrapper.GetOutputItemType(pickup.Type, setting);
                var pickupEv = new UpgradingPickupEventArgs(pickup, outPos, setting, defaultOut);
                Scp914Events.OnUpgradingPickup(pickupEv);
                if (!pickupEv.IsAllowed)
                {
                    continue;
                }

                Enums.ItemType finalType = pickupEv.IsOutputOverridden
                    ? pickupEv.OutputItemType
                    : (pickupEv.KnobSetting != setting
                        ? Scp914Wrapper.GetOutputItemType(pickup.Type, pickupEv.KnobSetting)
                        : pickupEv.OutputItemType);

                pickup.Position = pickupEv.OutputPosition;
                if (finalType == null || finalType == Enums.ItemType.None)
                {
                    pickup.Destroy();
                    if (TutorialManager.status)
                    {
                        UnityEngine.Object.FindObjectOfType<TutorialManager>()?.Tutorial3_KeycardBurnt();
                    }
                }
                else
                {
                    pickup.Type = finalType;
#if SERVER_IS_7
                    pickup.Base.RefreshDurability(false);
#elif SERVER_IS_8
                    pickup.Base.RefreshDurability(false, false);
#endif
                }
            }
        }

        if (teleportPlayers && upgradingEv.Players != null)
        {
            for (int i = 0; i < upgradingEv.Players.Count; i++)
            {
                PlayerWrapper player = upgradingEv.Players[i];
                if (player?.GameObject == null)
                {
                    continue;
                }

                Vector3 outPos = player.Position + moveVector;
                var playerEv = new UpgradingPlayerEventArgs(player, outPos, upgradeInventory, heldOnly, setting);
                Scp914Events.OnUpgradingPlayer(playerEv);
                if (!playerEv.IsAllowed)
                {
                    continue;
                }

                player.Position = playerEv.OutputPosition;
                if (!playerEv.UpgradeItems || player.Inventory == null)
                {
                    continue;
                }

                int heldIndex = player.Inventory.GetItemIndex();
                for (int idx = player.Inventory.items.Count - 1; idx >= 0; idx--)
                {
                    if (playerEv.HeldOnly && idx != heldIndex)
                    {
                        continue;
                    }

                    Inventory.SyncItemInfo syncInfo = player.Inventory.items[idx];
                    var itemWrapper = new ItemWrapper(player, syncInfo);
                    Enums.ItemType defaultOut = Scp914Wrapper.GetOutputItemType(itemWrapper.Type, playerEv.KnobSetting);
                    var itemEv = new UpgradingInventoryItemEventArgs(player, itemWrapper, playerEv.KnobSetting, defaultOut);
                    Scp914Events.OnUpgradingInventoryItem(itemEv);
                    if (!itemEv.IsAllowed)
                    {
                        continue;
                    }

                    Enums.ItemType finalItemType = itemEv.IsOutputOverridden
                        ? itemEv.OutputItemType
                        : (itemEv.KnobSetting != playerEv.KnobSetting
                            ? Scp914Wrapper.GetOutputItemType(itemWrapper.Type, itemEv.KnobSetting)
                            : itemEv.OutputItemType);

                    if (finalItemType == null || finalItemType == Enums.ItemType.None)
                    {
                        player.Inventory.items.RemoveAt(idx);
                    }
                    else
                    {
                        syncInfo.id = finalItemType.Value;
                        player.Inventory.items[idx] = syncInfo;
                    }
                }
            }
        }

        return false;
    }
}
#elif SERVER_GE_9 && SERVER_LE_10
[HarmonyPatch(typeof(global::Scp914.Scp914Machine), nameof(global::Scp914.Scp914Machine.ProcessItems))]
public static class UpgradingScp914Patch
{
    public static bool Prefix(global::Scp914.Scp914Machine __instance)
    {
        if (!NetworkServer.active || __instance == null || __instance.intake == null || __instance.output == null)
        {
            return false;
        }

        List<PlayerWrapper> players = Scp914Wrapper.GetPlayersInIntake();
        List<PickupWrapper> pickups = Scp914Wrapper.GetPickupsInIntake();
        Vector3 moveVector = __instance.output.position - __instance.intake.position;
        Scp914Mode mode = Scp914Wrapper.ConfigMode;
        Scp914KnobSetting setting = (Scp914KnobSetting)__instance.knobState;

        var upgradingEv = new UpgradingScp914EventArgs(players, pickups, moveVector, mode, setting);
        Scp914Events.OnUpgrading(upgradingEv);
        if (!upgradingEv.IsAllowed)
        {
            return false;
        }

        moveVector = upgradingEv.MoveVector;
        mode = upgradingEv.Mode;
        setting = upgradingEv.KnobSetting;

        bool upgradeDropped = (mode & Scp914Mode.Dropped) == Scp914Mode.Dropped;
        bool teleportPlayers = (mode & Scp914Mode.DroppedAndPlayerTeleport) == Scp914Mode.DroppedAndPlayerTeleport ||
                               (mode & Scp914Mode.Inventory) == Scp914Mode.Inventory;
        bool upgradeInventory = (mode & Scp914Mode.Inventory) == Scp914Mode.Inventory;
        bool heldOnly = upgradeInventory && (mode & Scp914Mode.Held) == Scp914Mode.Held;

        if (upgradeDropped && upgradingEv.Pickups != null)
        {
            for (int i = 0; i < upgradingEv.Pickups.Count; i++)
            {
                PickupWrapper pickup = upgradingEv.Pickups[i];
                if (pickup?.Base == null)
                {
                    continue;
                }

                Vector3 outPos = pickup.Position + moveVector;
                Enums.ItemType defaultOut = Scp914Wrapper.GetOutputItemType(pickup.Type, setting);
                var pickupEv = new UpgradingPickupEventArgs(pickup, outPos, setting, defaultOut);
                Scp914Events.OnUpgradingPickup(pickupEv);
                if (!pickupEv.IsAllowed)
                {
                    continue;
                }

                Enums.ItemType finalType = pickupEv.IsOutputOverridden
                    ? pickupEv.OutputItemType
                    : (pickupEv.KnobSetting != setting
                        ? Scp914Wrapper.GetOutputItemType(pickup.Type, pickupEv.KnobSetting)
                        : pickupEv.OutputItemType);

                pickup.Position = pickupEv.OutputPosition;
                if (finalType == null || finalType == Enums.ItemType.None || finalType.Value < global::ItemType.KeycardJanitor)
                {
                    pickup.Destroy();
                }
                else
                {
                    pickup.Base.SetIDFull(finalType.Value);
                }
            }
        }

        if (teleportPlayers && upgradingEv.Players != null)
        {
            for (int i = 0; i < upgradingEv.Players.Count; i++)
            {
                PlayerWrapper player = upgradingEv.Players[i];
                if (player?.GameObject == null)
                {
                    continue;
                }

                Vector3 outPos = player.Position + moveVector;
                var playerEv = new UpgradingPlayerEventArgs(player, outPos, upgradeInventory, heldOnly, setting);
                Scp914Events.OnUpgradingPlayer(playerEv);
                if (!playerEv.IsAllowed)
                {
                    continue;
                }

                player.Position = playerEv.OutputPosition;
                if (!playerEv.UpgradeItems || player.Inventory == null)
                {
                    continue;
                }

                int heldIndex = player.Inventory.GetItemIndex();
                for (int idx = player.Inventory.items.Count - 1; idx >= 0; idx--)
                {
                    if (playerEv.HeldOnly && idx != heldIndex)
                    {
                        continue;
                    }

                    Inventory.SyncItemInfo syncInfo = player.Inventory.items[idx];
                    var itemWrapper = new ItemWrapper(player, syncInfo);
                    Enums.ItemType defaultOut = Scp914Wrapper.GetOutputItemType(itemWrapper.Type, playerEv.KnobSetting);
                    var itemEv = new UpgradingInventoryItemEventArgs(player, itemWrapper, playerEv.KnobSetting, defaultOut);
                    Scp914Events.OnUpgradingInventoryItem(itemEv);
                    if (!itemEv.IsAllowed)
                    {
                        continue;
                    }

                    Enums.ItemType finalItemType = itemEv.IsOutputOverridden
                        ? itemEv.OutputItemType
                        : (itemEv.KnobSetting != playerEv.KnobSetting
                            ? Scp914Wrapper.GetOutputItemType(itemWrapper.Type, itemEv.KnobSetting)
                            : itemEv.OutputItemType);

                    if (finalItemType == null || finalItemType == Enums.ItemType.None || finalItemType.Value < global::ItemType.KeycardJanitor)
                    {
                        player.Inventory.items.RemoveAt(idx);
                    }
                    else
                    {
#if SERVER_IS_10
                        if (syncInfo.id != finalItemType.Value)
                        {
                            syncInfo.modBarrel = 0;
                            syncInfo.modOther = 0;
                            syncInfo.modSight = 0;
                        }
#endif
                        syncInfo.id = finalItemType.Value;
                        player.Inventory.items[idx] = syncInfo;
                    }
                }
            }
        }

        return false;
    }
}
#elif SERVER_GE_14
[HarmonyPatch(typeof(global::Scp914.Scp914Upgrader), nameof(global::Scp914.Scp914Upgrader.Upgrade))]
public static class UpgradingScp914Patch
{
    // The event's backing field; C# only allows += on it from outside the class.
    private static readonly System.Reflection.FieldInfo OnUpgradedField =
        AccessTools.Field(typeof(global::Scp914.Scp914Upgrader), "OnUpgraded");

    public static bool Prefix(
        global::Scp914.Scp914Mode mode,
        global::Scp914.Scp914KnobSetting setting)
    {
        ExecuteUpgrade(Scp914Wrapper.MoveVector, mode, setting);
        return false;
    }

    private static void RaiseUpgraded(global::Scp914.Scp914Result result, global::Scp914.Scp914KnobSetting setting)
    {
        // Lets the game finish firearm setup (attachments, ammo) on the resulting items.
        (OnUpgradedField?.GetValue(null) as Action<global::Scp914.Scp914Result, global::Scp914.Scp914KnobSetting>)?.Invoke(result, setting);
    }

    internal static void ExecuteUpgrade(
        Vector3 moveVector,
        global::Scp914.Scp914Mode mode,
        global::Scp914.Scp914KnobSetting setting)
    {
        if (!NetworkServer.active)
        {
            return;
        }

        List<PlayerWrapper> players = Scp914Wrapper.GetPlayersInIntake();
        List<PickupWrapper> pickups = Scp914Wrapper.GetPickupsInIntake();

        var upgradingEv = new UpgradingScp914EventArgs(
            players,
            pickups,
            moveVector,
            (Scp914Mode)mode,
            (Scp914KnobSetting)setting);
        Scp914Events.OnUpgrading(upgradingEv);
        if (!upgradingEv.IsAllowed)
        {
            return;
        }

        moveVector = upgradingEv.MoveVector;
        Scp914Mode effectiveMode = upgradingEv.Mode;
        Scp914KnobSetting effectiveSetting = upgradingEv.KnobSetting;

        bool upgradeDropped = (effectiveMode & Scp914Mode.Dropped) == Scp914Mode.Dropped;
        bool upgradeInventory = (effectiveMode & Scp914Mode.Inventory) == Scp914Mode.Inventory;
        bool heldOnly = upgradeInventory && (effectiveMode & Scp914Mode.Held) == Scp914Mode.Held;

        if (upgradingEv.Players != null)
        {
            for (int i = 0; i < upgradingEv.Players.Count; i++)
            {
                PlayerWrapper player = upgradingEv.Players[i];
                ReferenceHub hub = player?.ReferenceHub;
                if (hub == null)
                {
                    continue;
                }

                // The game also skips players hidden behind a wall (a physics linecast); UnityEngine.PhysicsModule
                // is not referenced, so that check is left out, as on the older versions.
                Vector3 outPos = player.Position + moveVector;
                var playerEv = new UpgradingPlayerEventArgs(player, outPos, upgradeInventory, heldOnly, effectiveSetting);
                Scp914Events.OnUpgradingPlayer(playerEv);
                if (!playerEv.IsAllowed)
                {
                    continue;
                }

                var labPlayerEv = new Scp914ProcessingPlayerEventArgs(
                    playerEv.OutputPosition, (global::Scp914.Scp914KnobSetting)playerEv.KnobSetting, hub);
                LabScp914Events.OnProcessingPlayer(labPlayerEv);
                if (!labPlayerEv.IsAllowed)
                {
                    continue;
                }

                Scp914KnobSetting playerSetting = (Scp914KnobSetting)labPlayerEv.KnobSetting;
                player.Position = labPlayerEv.NewPosition;
                if (!playerEv.UpgradeItems || player.Inventory == null)
                {
                    LabScp914Events.OnProcessedPlayer(new Scp914ProcessedPlayerEventArgs(
                        labPlayerEv.NewPosition, (global::Scp914.Scp914KnobSetting)playerSetting, hub));
                    continue;
                }

                var serials = new List<ushort>();
                foreach (KeyValuePair<ushort, ItemBase> kvp in player.Inventory.UserInventory.Items)
                {
                    if (!playerEv.HeldOnly || kvp.Key == player.Inventory.CurItem.SerialNumber)
                    {
                        serials.Add(kvp.Key);
                    }
                }

                for (int s = 0; s < serials.Count; s++)
                {
                    ushort serial = serials[s];
                    if (!player.Inventory.UserInventory.Items.TryGetValue(serial, out ItemBase itemBase) ||
                        !global::Scp914.Scp914Upgrader.TryGetProcessor(itemBase.ItemTypeId, out Scp914ItemProcessor processor))
                    {
                        continue;
                    }

                    var itemWrapper = new ItemWrapper(player, itemBase);
                    Enums.ItemType defaultOut = Scp914Wrapper.GetOutputItemType(itemWrapper.Type, playerSetting);
                    var itemEv = new UpgradingInventoryItemEventArgs(player, itemWrapper, playerSetting, defaultOut);
                    Scp914Events.OnUpgradingInventoryItem(itemEv);
                    if (!itemEv.IsAllowed)
                    {
                        continue;
                    }

                    var labItemEv = new Scp914ProcessingInventoryItemEventArgs(
                        itemBase, (global::Scp914.Scp914KnobSetting)itemEv.KnobSetting, hub);
                    LabScp914Events.OnProcessingInventoryItem(labItemEv);
                    if (!labItemEv.IsAllowed)
                    {
                        continue;
                    }

                    global::Scp914.Scp914KnobSetting nativeSetting = labItemEv.KnobSetting;
                    global::ItemType oldType = itemBase.ItemTypeId;
                    global::Scp914.Scp914Upgrader.OnInventoryItemUpgraded?.Invoke(itemBase, nativeSetting);

                    if (itemEv.IsOutputOverridden)
                    {
                        player.Inventory.ServerRemoveItem(serial, null);
                        if (itemEv.OutputItemType != null && itemEv.OutputItemType != Enums.ItemType.None)
                        {
                            player.AddItem(itemEv.OutputItemType);
                        }
                    }
                    else
                    {
                        global::Scp914.Scp914Result result = processor.UpgradeInventoryItem(nativeSetting, itemBase);
                        RaiseUpgraded(result, nativeSetting);
                        ItemBase resultItem = result.ResultingItems != null && result.ResultingItems.Length > 0
                            ? result.ResultingItems[0]
                            : null;
                        if (resultItem != null)
                        {
                            LabScp914Events.OnProcessedInventoryItem(
                                new Scp914ProcessedInventoryItemEventArgs(oldType, resultItem, nativeSetting, hub));
                        }
                    }
                }

                BodyArmorUtils.SetPlayerDirty(hub);
                LabScp914Events.OnProcessedPlayer(new Scp914ProcessedPlayerEventArgs(
                    labPlayerEv.NewPosition, (global::Scp914.Scp914KnobSetting)playerSetting, hub));
            }
        }

        if (upgradeDropped && upgradingEv.Pickups != null)
        {
            for (int i = 0; i < upgradingEv.Pickups.Count; i++)
            {
                PickupWrapper pickup = upgradingEv.Pickups[i];
                if (pickup?.Base == null || pickup.Base.Info.Locked)
                {
                    continue;
                }

                if (!global::Scp914.Scp914Upgrader.TryGetProcessor(pickup.Base.Info.ItemId, out Scp914ItemProcessor processor))
                {
                    continue;
                }

                Vector3 outPos = pickup.Position + moveVector;
                Enums.ItemType defaultOut = Scp914Wrapper.GetOutputItemType(pickup.Type, effectiveSetting);
                var pickupEv = new UpgradingPickupEventArgs(pickup, outPos, effectiveSetting, defaultOut);
                Scp914Events.OnUpgradingPickup(pickupEv);
                if (!pickupEv.IsAllowed)
                {
                    continue;
                }

                var labPickupEv = new Scp914ProcessingPickupEventArgs(
                    pickupEv.OutputPosition, (global::Scp914.Scp914KnobSetting)pickupEv.KnobSetting, pickup.Base);
                LabScp914Events.OnProcessingPickup(labPickupEv);
                if (!labPickupEv.IsAllowed)
                {
                    continue;
                }

                global::Scp914.Scp914KnobSetting nativeSetting = labPickupEv.KnobSetting;
                Vector3 newPosition = labPickupEv.NewPosition;
                global::ItemType oldType = pickup.Base.Info.ItemId;
                global::Scp914.Scp914Upgrader.OnPickupUpgraded?.Invoke(pickup.Base, nativeSetting);

                if (pickupEv.IsOutputOverridden)
                {
                    Quaternion rot = pickup.Rotation;
                    pickup.Destroy();
                    if (pickupEv.OutputItemType != null && pickupEv.OutputItemType != Enums.ItemType.None)
                    {
                        PickupWrapper.CreateAndSpawn(pickupEv.OutputItemType, newPosition, rot);
                    }
                }
                else
                {
                    // The processor always moves results by the game's own move vector; put them where the event says.
                    global::Scp914.Scp914Result result = processor.UpgradePickup(nativeSetting, pickup.Base);
                    RaiseUpgraded(result, nativeSetting);
                    ItemPickupBase resultPickup = null;
                    if (result.ResultingPickups != null)
                    {
                        for (int r = 0; r < result.ResultingPickups.Length; r++)
                        {
                            ItemPickupBase resulting = result.ResultingPickups[r];
                            if (resulting == null)
                            {
                                continue;
                            }

                            resulting.Position = newPosition;
                            resultPickup ??= resulting;
                        }
                    }

                    LabScp914Events.OnProcessedPickup(
                        new Scp914ProcessedPickupEventArgs(oldType, newPosition, nativeSetting, resultPickup));
                }
            }
        }
    }
}
#elif SERVER_GE_11
[HarmonyPatch(typeof(global::Scp914.Scp914Upgrader), "Upgrade")]
public static class UpgradingScp914Patch
{
    public static bool Prefix(
        Vector3 moveVector,
        global::Scp914.Scp914Mode mode,
        global::Scp914.Scp914KnobSetting setting)
    {
        ExecuteUpgrade(moveVector, mode, setting);
        return false;
    }

    internal static void ExecuteUpgrade(
        Vector3 moveVector,
        global::Scp914.Scp914Mode mode,
        global::Scp914.Scp914KnobSetting setting)
    {
        if (!NetworkServer.active)
        {
            return;
        }

        List<PlayerWrapper> players = Scp914Wrapper.GetPlayersInIntake();
        List<PickupWrapper> pickups = Scp914Wrapper.GetPickupsInIntake();

        var upgradingEv = new UpgradingScp914EventArgs(
            players,
            pickups,
            moveVector,
            (Scp914Mode)mode,
            (Scp914KnobSetting)setting);
        Scp914Events.OnUpgrading(upgradingEv);
        if (!upgradingEv.IsAllowed)
        {
            return;
        }

        moveVector = upgradingEv.MoveVector;
        Scp914Mode effectiveMode = upgradingEv.Mode;
        Scp914KnobSetting effectiveSetting = upgradingEv.KnobSetting;

        bool upgradeDropped = (effectiveMode & Scp914Mode.Dropped) == Scp914Mode.Dropped;
        bool upgradeInventory = (effectiveMode & Scp914Mode.Inventory) == Scp914Mode.Inventory;
        bool heldOnly = upgradeInventory && (effectiveMode & Scp914Mode.Held) == Scp914Mode.Held;

        if (upgradingEv.Players != null)
        {
            for (int i = 0; i < upgradingEv.Players.Count; i++)
            {
                PlayerWrapper player = upgradingEv.Players[i];
                if (player?.ReferenceHub == null)
                {
                    continue;
                }

                Vector3 outPos = player.Position + moveVector;
                var playerEv = new UpgradingPlayerEventArgs(player, outPos, upgradeInventory, heldOnly, effectiveSetting);
                Scp914Events.OnUpgradingPlayer(playerEv);
                if (!playerEv.IsAllowed)
                {
                    continue;
                }

                player.Position = playerEv.OutputPosition;
                if (!playerEv.UpgradeItems || player.Inventory == null)
                {
                    continue;
                }

                var serials = new List<ushort>();
                foreach (KeyValuePair<ushort, ItemBase> kvp in player.Inventory.UserInventory.Items)
                {
                    if (!playerEv.HeldOnly || kvp.Key == player.Inventory.CurItem.SerialNumber)
                    {
                        serials.Add(kvp.Key);
                    }
                }

                for (int s = 0; s < serials.Count; s++)
                {
                    ushort serial = serials[s];
                    if (!player.Inventory.UserInventory.Items.TryGetValue(serial, out ItemBase itemBase) ||
                        !global::Scp914.Scp914Upgrader.TryGetProcessor(itemBase.ItemTypeId, out Scp914ItemProcessor processor))
                    {
                        continue;
                    }

                    var itemWrapper = new ItemWrapper(player, itemBase);
                    Enums.ItemType defaultOut = Scp914Wrapper.GetOutputItemType(itemWrapper.Type, playerEv.KnobSetting);
                    var itemEv = new UpgradingInventoryItemEventArgs(player, itemWrapper, playerEv.KnobSetting, defaultOut);
                    Scp914Events.OnUpgradingInventoryItem(itemEv);
                    if (!itemEv.IsAllowed)
                    {
                        continue;
                    }

                    var nativeSetting = (global::Scp914.Scp914KnobSetting)itemEv.KnobSetting;
                    global::Scp914.Scp914Upgrader.OnInventoryItemUpgraded?.Invoke(itemBase, nativeSetting);

                    if (itemEv.IsOutputOverridden)
                    {
                        player.Inventory.ServerRemoveItem(serial, null);
                        if (itemEv.OutputItemType != null && itemEv.OutputItemType != Enums.ItemType.None)
                        {
                            player.AddItem(itemEv.OutputItemType);
                        }
                    }
                    else
                    {
                        processor.OnInventoryItemUpgraded(nativeSetting, player.ReferenceHub, serial);
                    }
                }

                BodyArmorUtils.RemoveEverythingExceedingLimits(
                    player.Inventory,
                    player.Inventory.TryGetBodyArmor(out BodyArmor bodyArmor) ? bodyArmor : null,
                    true,
                    true);
            }
        }

        if (upgradeDropped && upgradingEv.Pickups != null)
        {
            for (int i = 0; i < upgradingEv.Pickups.Count; i++)
            {
                PickupWrapper pickup = upgradingEv.Pickups[i];
                if (pickup?.Base == null || pickup.Base.Info.Locked)
                {
                    continue;
                }

                if (!global::Scp914.Scp914Upgrader.TryGetProcessor(pickup.Base.Info.ItemId, out Scp914ItemProcessor processor))
                {
                    continue;
                }

                Vector3 outPos = pickup.Position + moveVector;
                Enums.ItemType defaultOut = Scp914Wrapper.GetOutputItemType(pickup.Type, effectiveSetting);
                var pickupEv = new UpgradingPickupEventArgs(pickup, outPos, effectiveSetting, defaultOut);
                Scp914Events.OnUpgradingPickup(pickupEv);
                if (!pickupEv.IsAllowed)
                {
                    continue;
                }

                var nativeSetting = (global::Scp914.Scp914KnobSetting)pickupEv.KnobSetting;
                global::Scp914.Scp914Upgrader.OnPickupUpgraded?.Invoke(pickup.Base, nativeSetting);

                if (pickupEv.IsOutputOverridden)
                {
                    Quaternion rot = pickup.Rotation;
                    pickup.Destroy();
                    if (pickupEv.OutputItemType != null && pickupEv.OutputItemType != Enums.ItemType.None)
                    {
                        PickupWrapper.CreateAndSpawn(pickupEv.OutputItemType, pickupEv.OutputPosition, rot);
                    }
                }
                else
                {
                    processor.OnPickupUpgraded(nativeSetting, pickup.Base, pickupEv.OutputPosition);
                }
            }
        }
    }
}
#endif
