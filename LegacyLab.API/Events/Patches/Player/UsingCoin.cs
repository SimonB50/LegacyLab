#if SERVER_GE_11
using HarmonyLib;

using InventorySystem.Items.Coin;

using LegacyLab.API.Events.EventArgs.Player;

#if SERVER_IS_11
using Mirror;

using Utils.Networking;
#else
#if SERVER_GE_13
using InventorySystem.Items;
#endif
using InventorySystem.Items.Autosync;

using Mirror;

#if SERVER_GE_14
using LabApi.Events.Arguments.PlayerEvents;
#else
using PluginAPI.Events;
#endif
#endif

namespace LegacyLab.API.Events.Patches.Player;

/// <summary>
/// Replaces the server side of a coin flip (the vanilla logic is copied) to raise <c>PlayerUsingCoin</c> (cancellable,
/// result can be changed) and <c>PlayerUsedCoin</c>. On v12-v13 NW PluginAPI's coin events still run, on v14+ LabAPI's.
/// </summary>
#if SERVER_IS_11
[HarmonyPatch(typeof(CoinNetworkHandler), "ServerProcessMessage")]
#else
[HarmonyPatch(typeof(Coin), nameof(Coin.ServerProcessCmd))]
#endif
public static class UsingCoinPatch
{
#if SERVER_IS_11
    public static bool Prefix(NetworkConnection conn)
    {
        if (conn?.identity == null || !ReferenceHub.TryGetHub(conn.identity.gameObject, out ReferenceHub hub))
            return false;

        if (!hub._coinFlipRatelimit.CanExecute(true) || hub.inventory.CurItem.TypeId != ItemType.Coin)
            return false;

        ushort serial = hub.inventory.CurItem.SerialNumber;
        bool isTails = UnityEngine.Random.value >= 0.5f;

        var player = Features.Wrappers.Player.Get(hub.gameObject);
        Features.Wrappers.Item item = player?.CurrentItem;
        if (player != null)
        {
            var ev = new PlayerUsingCoinEventArgs(player, item, isTails);
            PlayerEvents.OnPlayerUsingCoin(ev);
            if (!ev.IsAllowed)
                return false;

            isTails = ev.IsTails;
        }

        new CoinNetworkHandler.CoinFlipMessage(serial, isTails).SendToAuthenticated(0);

        if (player != null)
            PlayerEvents.OnPlayerUsedCoin(new PlayerUsedCoinEventArgs(player, item, isTails));

        return false;
    }
#else
    public static bool Prefix(Coin __instance)
    {
        ReferenceHub owner = __instance.Owner;
        if (owner == null)
            return false;

        if (!owner.isLocalPlayer && __instance._lastUseSw.Elapsed.TotalSeconds < Coin.RateLimit)
            return false;

#if SERVER_GE_14
        if (owner.HasBlock(BlockedInteraction.ItemPrimaryAction))
            return false;

        bool isTails = UnityEngine.Random.value >= 0.5f;
        var labApiFlipping = new PlayerFlippingCoinEventArgs(owner, __instance, isTails);
        global::LabApi.Events.Handlers.PlayerEvents.OnFlippingCoin(labApiFlipping);
        if (!labApiFlipping.IsAllowed)
            return false;

        isTails = labApiFlipping.IsTails;
#else
#if SERVER_GE_13
        if (owner.HasBlock(BlockedInteraction.ItemPrimaryAction))
            return false;

        PlayerPreCoinFlipCancellationData.CoinFlipCancellation cancellation =
            global::PluginAPI.Events.EventManager.ExecuteEvent<PlayerPreCoinFlipCancellationData>(new PlayerPreCoinFlipEvent(owner)).Cancellation;
#else
        PlayerPreCoinFlipCancellationData.CoinFlipCancellation cancellation =
            global::PluginAPI.Events.EventManager.ExecuteEvent<PlayerPreCoinFlipCancellationData>(global::PluginAPI.Enums.ServerEventType.PlayerPreCoinFlip, owner).Cancellation;
#endif
        bool isTails;
        switch (cancellation)
        {
            case PlayerPreCoinFlipCancellationData.CoinFlipCancellation.Heads:
                isTails = false;
                break;
            case PlayerPreCoinFlipCancellationData.CoinFlipCancellation.Tails:
                isTails = true;
                break;
            case PlayerPreCoinFlipCancellationData.CoinFlipCancellation.PreventFlip:
                return false;
            default:
                isTails = UnityEngine.Random.value >= 0.5f;
                break;
        }
#endif

        var player = Features.Wrappers.Player.Get(owner.gameObject);
        Features.Wrappers.Item item = player != null ? new Features.Wrappers.Item(player, __instance) : null;
        if (player != null)
        {
            var ev = new PlayerUsingCoinEventArgs(player, item, isTails);
            PlayerEvents.OnPlayerUsingCoin(ev);
            if (!ev.IsAllowed)
                return false;

            isTails = ev.IsTails;
        }

#if SERVER_GE_14
#elif SERVER_GE_13
        if (!global::PluginAPI.Events.EventManager.ExecuteEvent(new PlayerCoinFlipEvent(owner, isTails)))
            return false;
#else
        if (!global::PluginAPI.Events.EventManager.ExecuteEvent(global::PluginAPI.Enums.ServerEventType.PlayerCoinFlip, owner, isTails))
            return false;
#endif

        __instance._lastUseSw.Restart();
#if SERVER_GE_14
        using (new AutosyncRpc(__instance.ItemId, out NetworkWriter writer))
#else
        using (new AutosyncRpc(__instance, true, out NetworkWriter writer))
#endif
        {
#if SERVER_GE_13
            writer.WriteBool(isTails);
#else
            writer.WriteBoolean(isTails);
#endif
        }

#if SERVER_GE_14
        global::LabApi.Events.Handlers.PlayerEvents.OnFlippedCoin(new PlayerFlippedCoinEventArgs(owner, __instance, isTails));
#endif

        if (player != null)
            PlayerEvents.OnPlayerUsedCoin(new PlayerUsedCoinEventArgs(player, item, isTails));

        return false;
    }
#endif
}
#endif
