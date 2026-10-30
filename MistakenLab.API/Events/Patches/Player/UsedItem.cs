using System;
using System.Collections.Generic;
using System.Reflection;

using HarmonyLib;

#if SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
using InventorySystem.Items.Usables;
#endif

using MistakenLab.API.Events.EventArgs.Player;

namespace MistakenLab.API.Events.Patches.Player;

#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8
[HarmonyPatch(typeof(Medkit), "CmdUseMedkit")]
#elif SERVER_IS_9 || SERVER_IS_10
[HarmonyPatch(typeof(ConsumableAndWearableItems), "SendRpc")]
#elif SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
[HarmonyPatch]
#endif
public class UsedItemPatch
{
#if SERVER_IS_5 || SERVER_IS_6
    public static void Prefix(Medkit __instance, out Features.Wrappers.Item __state)
    {
        __state = null;
        if (__instance == null)
            return;

        var player = Features.Wrappers.Player.Get(__instance.gameObject);
        if (player == null)
            return;

        __state = player.CurrentItem;
        if (__state == null && __instance.inv != null)
        {
            for (int i = 0; i < __instance.inv.items.Count; i++)
            {
                if (__instance.inv.items[i].id == 14)
                {
                    __state = new Features.Wrappers.Item(player, __instance.inv.items[i]);
                    break;
                }
            }
        }
    }

    public static void Postfix(Medkit __instance, Features.Wrappers.Item __state)
    {
        if (__instance == null || __state == null)
            return;

        var player = Features.Wrappers.Player.Get(__instance.gameObject);
        if (player == null)
            return;

        PlayerEvents.OnPlayerUsedItem(new PlayerUsedItemEventArgs(player, __state));
    }
#elif SERVER_IS_7 || SERVER_IS_8
    public static void Prefix(Medkit __instance, int id, out Features.Wrappers.Item __state)
    {
        __state = null;
        if (__instance == null)
            return;

        var player = Features.Wrappers.Player.Get(__instance.gameObject);
        if (player == null)
            return;

        __state = player.CurrentItem;
        if (__state == null && __instance.Medkits != null && id >= 0 && id < __instance.Medkits.Length && __instance.inv != null)
        {
            int targetId = __instance.Medkits[id].InventoryID;
            for (int i = 0; i < __instance.inv.items.Count; i++)
            {
                if (__instance.inv.items[i].id == targetId)
                {
                    __state = new Features.Wrappers.Item(player, __instance.inv.items[i]);
                    break;
                }
            }
        }
    }

    public static void Postfix(Medkit __instance, Features.Wrappers.Item __state)
    {
        if (__instance == null || __state == null)
            return;

        var player = Features.Wrappers.Player.Get(__instance.gameObject);
        if (player == null)
            return;

        PlayerEvents.OnPlayerUsedItem(new PlayerUsedItemEventArgs(player, __state));
    }
#elif SERVER_IS_9
    public static void Postfix(ConsumableAndWearableItems __instance, ConsumableAndWearableItems.HealAnimation animation, int mid)
    {
        if (__instance == null || animation != ConsumableAndWearableItems.HealAnimation.DequipMedicalItem)
            return;

        if (mid < 0 || __instance.usableItems == null || mid >= __instance.usableItems.Length)
            return;

        var player = Features.Wrappers.Player.Get(__instance.gameObject);
        if (player == null)
            return;

        var rawType = __instance.usableItems[mid].inventoryID;
        var info = new Inventory.SyncItemInfo { id = rawType };
        var item = new Features.Wrappers.Item(player, info);

        PlayerEvents.OnPlayerUsedItem(new PlayerUsedItemEventArgs(player, item));
    }
#elif SERVER_IS_10
    public static void Postfix(ConsumableAndWearableItems __instance, ConsumableAndWearableItems.HealAnimation healAnimation, int mid)
    {
        if (__instance == null || healAnimation != ConsumableAndWearableItems.HealAnimation.DequipMedicalItem)
            return;

        if (mid < 0 || __instance.usableItems == null || mid >= __instance.usableItems.Length)
            return;

        var player = Features.Wrappers.Player.Get(__instance.gameObject);
        if (player == null)
            return;

        var rawType = __instance.usableItems[mid].inventoryID;
        var info = new Inventory.SyncItemInfo { id = rawType };
        var item = new Features.Wrappers.Item(player, info);

        PlayerEvents.OnPlayerUsedItem(new PlayerUsedItemEventArgs(player, item));
    }
#elif SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
    public static IEnumerable<MethodBase> TargetMethods()
    {
        yield return AccessTools.Method(typeof(Consumable), nameof(Consumable.ServerOnUsingCompleted));

        string[] types = new[]
        {
            "InventorySystem.Items.Usables.Scp1576.Scp1576Item, Assembly-CSharp",
            "InventorySystem.Items.Usables.Scp244.Scp244Item, Assembly-CSharp",
            "InventorySystem.Items.Usables.Scp268, Assembly-CSharp",
            "InventorySystem.Items.Usables.Scp330.Scp330Bag, Assembly-CSharp",
        };

        foreach (string typeName in types)
        {
            Type t = Type.GetType(typeName);
            if (t != null)
            {
                MethodInfo m = AccessTools.Method(t, "ServerOnUsingCompleted");
                if (m != null)
                    yield return m;
            }
        }
    }

    public static void Prefix(UsableItem __instance)
    {
        if (__instance == null || __instance.Owner == null)
            return;

        var player = Features.Wrappers.Player.Get(__instance.Owner.gameObject);
        if (player == null)
            return;

        var item = new Features.Wrappers.Item(player, __instance);
        PlayerEvents.OnPlayerUsedItem(new PlayerUsedItemEventArgs(player, item));
    }
#endif
}
