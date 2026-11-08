using System;
using System.Collections.Generic;

using HarmonyLib;

#if SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
using InventorySystem;
using InventorySystem.Items;
using InventorySystem.Items.Armor;
using InventorySystem.Items.Pickups;
using Scp914.Processors;
#endif
using MistakenLab.API.Enums;
using MistakenLab.API.Events.EventArgs.Scp914;
using UnityEngine;

#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8
using UnityEngine.Networking;
#elif SERVER_IS_9 || SERVER_IS_10 || SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
using Mirror;
#endif

using ItemWrapper = MistakenLab.API.Features.Wrappers.Item;
using PickupWrapper = MistakenLab.API.Features.Wrappers.Pickup;
using PlayerWrapper = MistakenLab.API.Features.Wrappers.Player;
using Scp914Wrapper = MistakenLab.API.Features.Wrappers.Scp914;

namespace MistakenLab.API.Events.Patches.Scp914;

#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8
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

#if SERVER_IS_5 || SERVER_IS_6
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
#elif SERVER_IS_9 || SERVER_IS_10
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
#elif SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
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
