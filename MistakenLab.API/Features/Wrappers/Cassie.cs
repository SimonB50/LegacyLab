namespace MistakenLab.API.Features.Wrappers;

public static class Cassie
{
    public static bool IsSpeaking
    {
        get
        {
#if SERVER_IS_5 || SERVER_IS_6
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
#elif SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
        Respawning.RespawnEffectsController.PlayCassieAnnouncement(words, makeHold, makeNoise, isSubtitles);
#endif
    }

    public static void GlitchyMessage(string words, float glitchChance, float jamChance)
    {
        if (string.IsNullOrEmpty(words))
        {
            return;
        }

#if SERVER_IS_7 || SERVER_IS_8
        Message(words, makeHold: false, makeNoise: true);
#elif SERVER_IS_9 || SERVER_IS_10 || SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
        NineTailedFoxAnnouncer.singleton?.ServerOnlyAddGlitchyPhrase(words, glitchChance, jamChance);
#endif
    }

    public static void Clear()
    {
#if SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9 || SERVER_IS_10
        NineTailedFoxAnnouncer.singleton?.queue.Clear();
#elif SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
        Respawning.RespawnEffectsController.ClearQueue();
#endif
    }

    public static float CalculateDuration(string words, bool rawNumber = false, float speed = 1f)
    {
        if (string.IsNullOrEmpty(words))
        {
            return 0f;
        }

#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7
        return 0f;
#elif SERVER_IS_8 || SERVER_IS_9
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
