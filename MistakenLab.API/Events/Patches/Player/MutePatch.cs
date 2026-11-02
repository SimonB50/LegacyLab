using System.Collections.Generic;

using HarmonyLib;

using MistakenLab.API.Events.EventArgs.Player;
using MistakenLab.API.Features.Wrappers;

using UnityEngine;

#if SERVER_IS_5 || SERVER_IS_6
using UnityEngine.Networking;
#endif

namespace MistakenLab.API.Events.Patches.Player;

public static class MutePatch
{
    [System.ThreadStatic]
    private static Features.Wrappers.Player _currentIssuer;

    public static Features.Wrappers.Player CurrentIssuer
    {
        get => _currentIssuer;
        set => _currentIssuer = value;
    }

#if SERVER_IS_5 || SERVER_IS_6
    private static readonly HashSet<int> MutedPlayerIds = new();
    private static readonly HashSet<int> IntercomMutedPlayerIds = new();

    static MutePatch()
    {
        PlayerEvents.PlayerLeft += ev =>
        {
            if (ev?.Player != null)
            {
                MutedPlayerIds.Remove(ev.Player.Id);
                IntercomMutedPlayerIds.Remove(ev.Player.Id);
            }
        };
    }

    public static bool IsMuted(Features.Wrappers.Player player)
        => player != null && MutedPlayerIds.Contains(player.Id);

    public static bool IsIntercomMuted(Features.Wrappers.Player player)
        => player != null && IntercomMutedPlayerIds.Contains(player.Id);

    public static void SetMuted(Features.Wrappers.Player player, bool isIntercom, bool muted, Features.Wrappers.Player issuer = null)
    {
        if (player == null)
        {
            return;
        }

        bool changed;
        if (isIntercom)
        {
            changed = muted ? IntercomMutedPlayerIds.Add(player.Id) : IntercomMutedPlayerIds.Remove(player.Id);
            if (muted)
            {
                var intercoms = Object.FindObjectsOfType<global::Intercom>();
                foreach (var icom in intercoms)
                {
                    if (icom != null && icom.speaker == player.GameObject)
                    {
                        icom.RequestTransmission(null);
                    }
                }
            }
        }
        else
        {
            changed = muted ? MutedPlayerIds.Add(player.Id) : MutedPlayerIds.Remove(player.Id);
        }

        if (changed)
        {
            if (muted)
            {
                PlayerEvents.OnPlayerMuted(new PlayerMutedEventArgs(player, issuer ?? CurrentIssuer, isIntercom));
            }
            else
            {
                PlayerEvents.OnPlayerUnmuted(new PlayerUnmutedEventArgs(player, issuer ?? CurrentIssuer, isIntercom));
            }
        }
    }
#endif
}

#if SERVER_IS_5 || SERVER_IS_6
[HarmonyPatch(typeof(Dissonance.Integrations.UNet_HLAPI.HlapiServer), "OnMessageReceivedHandler")]
public static class HlapiServerOnMessagePatch
{
    public static bool Prefix(NetworkMessage netmsg)
    {
        if (netmsg?.conn == null)
        {
            return true;
        }

        GameObject root = global::GameConsole.Console.FindConnectedRoot(netmsg.conn);
        if (root == null)
        {
            return true;
        }

        var player = Features.Wrappers.Player.Get(root);
        if (player != null && MutePatch.IsMuted(player))
        {
            return false;
        }

        return true;
    }
}

[HarmonyPatch(typeof(global::Intercom), nameof(global::Intercom.RequestTransmission))]
public static class IntercomRequestTransmissionPatch
{
    public static bool Prefix(GameObject spk)
    {
        if (spk == null)
        {
            return true;
        }

        var player = Features.Wrappers.Player.Get(spk);
        if (player != null && (MutePatch.IsIntercomMuted(player) || MutePatch.IsMuted(player)))
        {
            return false;
        }

        return true;
    }
}
#endif

#if SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9 || SERVER_IS_10
[HarmonyPatch(typeof(CharacterClassManager), nameof(CharacterClassManager.SetMuted))]
public static class CcmSetMutedPatch
{
    public static void Prefix(CharacterClassManager __instance, out bool __state)
    {
        __state = __instance != null && __instance.NetworkMuted;
    }

    public static void Postfix(CharacterClassManager __instance, bool i, bool __state)
    {
        if (__instance == null || __state == i)
        {
            return;
        }

        var player = Features.Wrappers.Player.Get(__instance.gameObject);
        if (player == null)
        {
            return;
        }

        var issuer = MutePatch.CurrentIssuer;
        if (i)
        {
            PlayerEvents.OnPlayerMuted(new PlayerMutedEventArgs(player, issuer, isIntercom: false));
        }
        else
        {
            PlayerEvents.OnPlayerUnmuted(new PlayerUnmutedEventArgs(player, issuer, isIntercom: false));
        }
    }
}
#endif

#if SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9 || SERVER_IS_10 || SERVER_IS_11
[HarmonyPatch(typeof(CharacterClassManager), nameof(CharacterClassManager.NetworkIntercomMuted), MethodType.Setter)]
public static class CcmSetIntercomMutedPatch
{
    public static void Prefix(CharacterClassManager __instance, out bool __state)
    {
        __state = __instance != null && __instance.NetworkIntercomMuted;
    }

    public static void Postfix(CharacterClassManager __instance, bool value, bool __state)
    {
        if (__instance == null || __state == value)
        {
            return;
        }

        var player = Features.Wrappers.Player.Get(__instance.gameObject);
        if (player == null)
        {
            return;
        }

        var issuer = MutePatch.CurrentIssuer;
        if (value)
        {
            PlayerEvents.OnPlayerMuted(new PlayerMutedEventArgs(player, issuer, isIntercom: true));
        }
        else
        {
            PlayerEvents.OnPlayerUnmuted(new PlayerUnmutedEventArgs(player, issuer, isIntercom: true));
        }
    }
}
#endif

#if SERVER_IS_11
[HarmonyPatch(typeof(Assets._Scripts.Dissonance.DissonanceUserSetup), nameof(Assets._Scripts.Dissonance.DissonanceUserSetup.AdministrativelyMuted), MethodType.Setter)]
public static class DissonanceUserSetupSetMutedPatch
{
    public static void Prefix(Assets._Scripts.Dissonance.DissonanceUserSetup __instance, out bool __state)
    {
        __state = __instance != null && __instance.AdministrativelyMuted;
    }

    public static void Postfix(Assets._Scripts.Dissonance.DissonanceUserSetup __instance, bool value, bool __state)
    {
        if (__instance == null || __state == value)
        {
            return;
        }

        var player = Features.Wrappers.Player.Get(__instance.gameObject);
        if (player == null)
        {
            return;
        }

        var issuer = MutePatch.CurrentIssuer;
        if (value)
        {
            PlayerEvents.OnPlayerMuted(new PlayerMutedEventArgs(player, issuer, isIntercom: false));
        }
        else
        {
            PlayerEvents.OnPlayerUnmuted(new PlayerUnmutedEventArgs(player, issuer, isIntercom: false));
        }
    }
}
#endif

#if SERVER_IS_12 || SERVER_IS_13
[HarmonyPatch(typeof(VoiceChat.VoiceChatMutes), nameof(VoiceChat.VoiceChatMutes.SetFlags))]
public static class VoiceChatMutesSetFlagsPatch
{
    public static void Prefix(ReferenceHub hub, out VoiceChat.VcMuteFlags __state)
    {
        __state = hub != null ? VoiceChat.VoiceChatMutes.GetFlags(hub) : VoiceChat.VcMuteFlags.None;
    }

    public static void Postfix(ReferenceHub hub, VoiceChat.VcMuteFlags flags, VoiceChat.VcMuteFlags __state)
    {
        if (hub == null)
        {
            return;
        }

        var player = Features.Wrappers.Player.Get(hub.gameObject);
        if (player == null || string.IsNullOrEmpty(player.UserId))
        {
            return;
        }

        var issuer = MutePatch.CurrentIssuer;

        bool prevReg = (__state & VoiceChat.VcMuteFlags.LocalRegular) != VoiceChat.VcMuteFlags.None;
        bool currReg = (flags & VoiceChat.VcMuteFlags.LocalRegular) != VoiceChat.VcMuteFlags.None;
        if (currReg != prevReg)
        {
            if (currReg)
            {
                PlayerEvents.OnPlayerMuted(new PlayerMutedEventArgs(player, issuer, isIntercom: false));
            }
            else
            {
                PlayerEvents.OnPlayerUnmuted(new PlayerUnmutedEventArgs(player, issuer, isIntercom: false));
            }
        }

        bool prevIcom = (__state & VoiceChat.VcMuteFlags.LocalIntercom) != VoiceChat.VcMuteFlags.None;
        bool currIcom = (flags & VoiceChat.VcMuteFlags.LocalIntercom) != VoiceChat.VcMuteFlags.None;
        if (currIcom != prevIcom)
        {
            if (currIcom)
            {
                PlayerEvents.OnPlayerMuted(new PlayerMutedEventArgs(player, issuer, isIntercom: true));
            }
            else
            {
                PlayerEvents.OnPlayerUnmuted(new PlayerUnmutedEventArgs(player, issuer, isIntercom: true));
            }
        }
    }
}
#endif
