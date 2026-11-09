using UnityEngine;

#if SERVER_GE_12
using PlayerRoles.Voice;
#endif

using PlayerWrapper = LegacyLab.API.Features.Wrappers.Player;

namespace LegacyLab.API.Features.Wrappers;

public static class Intercom
{
#if SERVER_LE_11
    public static global::Intercom Host => global::Intercom.host != null ? global::Intercom.host : Object.FindObjectOfType<global::Intercom>();
#elif SERVER_GE_12
    public static PlayerRoles.Voice.Intercom Host => PlayerRoles.Voice.Intercom._singleton != null ? PlayerRoles.Voice.Intercom._singleton : Object.FindObjectOfType<PlayerRoles.Voice.Intercom>();
#endif

    public static PlayerWrapper Speaker
    {
        get
        {
#if SERVER_LE_11
            return Host != null && Host.speaker != null ? PlayerWrapper.Get(Host.speaker) : null;
#elif SERVER_GE_12
            return Host != null && Host._curSpeaker != null ? PlayerWrapper.Get(Host._curSpeaker) : null;
#endif
        }
    }

    public static bool IsSpeaking
    {
        get
        {
#if SERVER_LE_7
            return Host != null && Host.speaker != null;
#elif SERVER_GE_8 && SERVER_LE_11
            return Host != null && Host.speaking;
#elif SERVER_GE_12
            return PlayerRoles.Voice.Intercom.State == PlayerRoles.Voice.IntercomState.InUse;
#endif
        }
    }

    public static float RemainingCooldown
    {
        get
        {
#if SERVER_LE_11
            return Host != null ? Host.remainingCooldown : 0f;
#elif SERVER_GE_12
            return PlayerRoles.Voice.Intercom.State == PlayerRoles.Voice.IntercomState.Cooldown && Host != null ? Host.RemainingTime : 0f;
#endif
        }

        set
        {
#if SERVER_LE_11
            if (Host != null)
            {
                Host.remainingCooldown = value;
            }
#elif SERVER_GE_12
            if (Host != null && PlayerRoles.Voice.Intercom.State == PlayerRoles.Voice.IntercomState.Cooldown)
            {
                Host.Network_nextTime = Mirror.NetworkTime.time + (double)value;
            }
#endif
        }
    }

    public static float SpeechRemainingTime
    {
        get
        {
#if SERVER_LE_11
            return Host != null ? Host.speechRemainingTime : 0f;
#elif SERVER_GE_12
            return PlayerRoles.Voice.Intercom.State == PlayerRoles.Voice.IntercomState.InUse && Host != null ? Host.RemainingTime : 0f;
#endif
        }

        set
        {
#if SERVER_LE_11
            if (Host != null)
            {
                Host.speechRemainingTime = value;
            }
#elif SERVER_GE_12
            if (Host != null && PlayerRoles.Voice.Intercom.State == PlayerRoles.Voice.IntercomState.InUse)
            {
                Host.Network_nextTime = Mirror.NetworkTime.time + (double)value;
            }
#endif
        }
    }

    public static string CustomText
    {
        get
        {
#if SERVER_LE_8
            return Host != null ? Host.content : string.Empty;
#elif SERVER_IS_9
            return Host != null ? Host.intercomText : string.Empty;
#elif SERVER_GE_10 && SERVER_LE_11
            return Host != null ? Host.CustomContent : string.Empty;
#elif SERVER_GE_12
            var display = PlayerRoles.Voice.IntercomDisplay._singleton;
            return display != null ? display.Network_overrideText : string.Empty;
#endif
        }

        set
        {
#if SERVER_LE_8
            if (Host != null)
            {
                Host.content = value;
                Host.CallRpcUpdateText(value);
            }
#elif SERVER_IS_9
            if (Host != null)
            {
                Host.intercomText = value;
                Host.UpdateIntercomText(value);
            }
#elif SERVER_IS_10
            if (Host != null)
            {
                Host.CustomContent = value;
                Host.UpdateIntercomText(value);
            }
#elif SERVER_IS_11
            if (Host != null)
            {
                Host.CustomContent = value;
                Host.UpdateIntercomText(string.Empty, value);
            }
#elif SERVER_GE_12
            PlayerRoles.Voice.IntercomDisplay.TrySetDisplay(value);
#endif
        }
    }

    public static void Reset()
    {
#if SERVER_LE_7
        if (Host != null)
        {
            Host.remainingCooldown = 0f;
            Host.speechRemainingTime = 0f;
            Host.inUse = false;
            Host.speaker = null;
            Host.Networkspeaker = null;
        }
#elif SERVER_GE_8 && SERVER_LE_11
        if (Host != null)
        {
            Host.remainingCooldown = 0f;
            Host.speechRemainingTime = 0f;
            Host.speaking = false;
            Host.speaker = null;
            Host.Networkspeaker = null;
        }
#elif SERVER_GE_12
        PlayerRoles.Voice.Intercom.State = PlayerRoles.Voice.IntercomState.Ready;
#endif
    }
}
