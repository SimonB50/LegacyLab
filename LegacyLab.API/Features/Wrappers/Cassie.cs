namespace LegacyLab.API.Features.Wrappers;

public static class Cassie
{
    public static bool IsSpeaking
    {
        get
        {
#if SERVER_LE_6
            return false;
#else
            return NineTailedFoxAnnouncer.singleton != null && NineTailedFoxAnnouncer.singleton.queue.Count > 0;
#endif
        }
    }

    public static void Message(string words, bool makeHold = false, bool makeNoise = true, bool isSubtitles = false)
    {
        if (string.IsNullOrEmpty(words))
        {
            return;
        }

#if SERVER_IS_7
        NineTailedFoxAnnouncer.singleton?.AddPhraseToQueue(words);
#elif SERVER_IS_8
        if (PlayerManager.localPlayer != null)
        {
            PlayerManager.localPlayer.GetComponent<MTFRespawn>()?.CallRpcPlayCustomAnnouncement(words, makeHold);
        }
#elif SERVER_IS_9
        if (PlayerManager.localPlayer != null)
        {
            PlayerManager.localPlayer.GetComponent<MTFRespawn>()?.RpcPlayCustomAnnouncement(words, makeHold, makeNoise);
        }
#elif SERVER_IS_10
        Respawning.RespawnEffectsController.PlayCassieAnnouncement(words, makeHold, makeNoise);
#elif SERVER_GE_11
        Respawning.RespawnEffectsController.PlayCassieAnnouncement(words, makeHold, makeNoise, isSubtitles);
#endif
    }

    public static void GlitchyMessage(string words, float glitchChance, float jamChance)
    {
        if (string.IsNullOrEmpty(words))
        {
            return;
        }

#if SERVER_GE_7 && SERVER_LE_8
        Message(words, makeHold: false, makeNoise: true);
#elif SERVER_GE_9
        NineTailedFoxAnnouncer.singleton?.ServerOnlyAddGlitchyPhrase(words, glitchChance, jamChance);
#endif
    }

    public static void Clear()
    {
#if SERVER_GE_7 && SERVER_LE_10
        NineTailedFoxAnnouncer.singleton?.queue.Clear();
#elif SERVER_GE_11
        Respawning.RespawnEffectsController.ClearQueue();
#endif
    }

    public static float CalculateDuration(string words, bool rawNumber = false, float speed = 1f)
    {
        if (string.IsNullOrEmpty(words))
        {
            return 0f;
        }

#if SERVER_LE_7
        return 0f;
#elif SERVER_GE_8 && SERVER_LE_9
        return NineTailedFoxAnnouncer.singleton != null
            ? NineTailedFoxAnnouncer.singleton.CalculateDuration(words, rawNumber)
            : 0f;
#else
        return NineTailedFoxAnnouncer.singleton != null
            ? NineTailedFoxAnnouncer.singleton.CalculateDuration(words, rawNumber, speed)
            : 0f;
#endif
    }
}
