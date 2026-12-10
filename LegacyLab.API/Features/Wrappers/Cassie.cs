namespace LegacyLab.API.Features.Wrappers;

public static class Cassie
{
    public static bool IsSpeaking
    {
        get
        {
#if SERVER_LE_6
            return false;
#elif SERVER_GE_14
            return global::Cassie.CassieAnnouncementDispatcher.CurrentAnnouncement != null;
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
#elif SERVER_GE_11 && SERVER_LE_13
        Respawning.RespawnEffectsController.PlayCassieAnnouncement(words, makeHold, makeNoise, isSubtitles);
#elif SERVER_GE_14
        // v14 has no "hold" option; makeNoise is the background noise, isSubtitles auto-generates subtitles.
        global::Cassie.CassieAnnouncementDispatcher.AddToQueue(new global::Cassie.CassieAnnouncement(new global::Cassie.CassieTtsPayload(words, isSubtitles, makeNoise), 0f, 1f));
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
#elif SERVER_GE_9 && SERVER_LE_13
        NineTailedFoxAnnouncer.singleton?.ServerOnlyAddGlitchyPhrase(words, glitchChance, jamChance);
#elif SERVER_GE_14
        string glitched = global::Cassie.CassieGlitchifier.Glitchify(words, glitchChance, jamChance);
        global::Cassie.CassieAnnouncementDispatcher.AddToQueue(new global::Cassie.CassieAnnouncement(new global::Cassie.CassieTtsPayload(glitched, true, true), 0f, 0f));
#endif
    }

    public static void Clear()
    {
#if SERVER_GE_7 && SERVER_LE_10
        NineTailedFoxAnnouncer.singleton?.queue.Clear();
#elif SERVER_GE_11 && SERVER_LE_13
        Respawning.RespawnEffectsController.ClearQueue();
#elif SERVER_GE_14
        global::Cassie.CassieAnnouncementDispatcher.ClearAll();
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
#elif SERVER_GE_14
        // v14 has no raw-number mode; speed is the playback pitch.
        var modifiers = new global::Cassie.CassiePlaybackModifiers { Pitch = speed };
        return (float)global::LabApi.Features.Wrappers.Announcer.CalculateDuration(words, modifiers);
#else
        return NineTailedFoxAnnouncer.singleton != null
            ? NineTailedFoxAnnouncer.singleton.CalculateDuration(words, rawNumber, speed)
            : 0f;
#endif
    }
}
