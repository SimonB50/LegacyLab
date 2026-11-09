using HarmonyLib;

using LegacyLab.API.Events.EventArgs.Intercom;

#if SERVER_GE_12
using PlayerRoles.Voice;
#endif

using UnityEngine;

using PlayerWrapper = LegacyLab.API.Features.Wrappers.Player;

namespace LegacyLab.API.Events.Patches.Intercom;

#if SERVER_LE_11
[HarmonyPatch(typeof(global::Intercom), nameof(global::Intercom.RequestTransmission))]
public static class IntercomRequestTransmissionPatch
{
    public static bool Prefix(global::Intercom __instance, GameObject spk)
    {
        if (spk == null)
        {
            return true;
        }

        PlayerWrapper player = PlayerWrapper.Get(spk);
        if (player == null)
        {
            return true;
        }

        var ev = new IntercomSpeakingEventArgs(player);
        IntercomEvents.OnSpeaking(ev);
        return ev.IsAllowed;
    }
}

[HarmonyPatch(typeof(global::Intercom), nameof(global::Intercom.Networkspeaker), MethodType.Setter)]
public static class IntercomNetworkspeakerPatch
{
    public static void Prefix(global::Intercom __instance, GameObject value)
    {
        if (value == null && __instance != null && __instance.speaker != null)
        {
            PlayerWrapper player = PlayerWrapper.Get(__instance.speaker);
            if (player != null)
            {
                IntercomEvents.OnSpeechEnded(new IntercomSpeechEndedEventArgs(player));
            }
        }
    }
}
#elif SERVER_GE_12
[HarmonyPatch(typeof(PlayerRoles.Voice.Intercom), nameof(PlayerRoles.Voice.Intercom.State), MethodType.Setter)]
public static class IntercomStatePatch
{
    public static bool Prefix(ref PlayerRoles.Voice.IntercomState value)
    {
        var icom = PlayerRoles.Voice.Intercom._singleton;
        if (icom == null)
        {
            return true;
        }

        if (value == PlayerRoles.Voice.IntercomState.Starting)
        {
            PlayerWrapper player = icom._curSpeaker != null ? PlayerWrapper.Get(icom._curSpeaker) : null;
            if (player != null)
            {
                var ev = new IntercomSpeakingEventArgs(player);
                IntercomEvents.OnSpeaking(ev);
                if (!ev.IsAllowed)
                {
                    icom._curSpeaker = null;
                    return false;
                }
            }
        }
        else if (value == PlayerRoles.Voice.IntercomState.Cooldown)
        {
            PlayerWrapper player = icom._curSpeaker != null ? PlayerWrapper.Get(icom._curSpeaker) : null;
            if (player != null)
            {
                IntercomEvents.OnSpeechEnded(new IntercomSpeechEndedEventArgs(player));
            }
        }

        return true;
    }
}
#endif
