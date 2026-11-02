#if SERVER_IS_10 || SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
using LightContainmentZoneDecontamination;
using Mirror;
#endif
using UnityEngine;

namespace MistakenLab.API.Features.Wrappers;

public static class Decontamination
{
#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9
    private static DecontaminationLCZ cachedController;

    public static DecontaminationLCZ Controller
    {
        get
        {
            if (cachedController != null)
            {
                return cachedController;
            }

            if (PlayerManager.localPlayer != null)
            {
                cachedController = PlayerManager.localPlayer.GetComponent<DecontaminationLCZ>();
                if (cachedController != null)
                {
                    return cachedController;
                }
            }

            cachedController = Object.FindObjectOfType<DecontaminationLCZ>();
            return cachedController;
        }
    }
#elif SERVER_IS_10 || SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
    public static DecontaminationController Controller => DecontaminationController.Singleton;
#endif

    internal static bool IsDecontaminatingInternal { get; set; }

    public static bool IsDecontaminating
    {
        get
        {
#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9
            return IsDecontaminatingInternal;
#elif SERVER_IS_10 || SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
            return (Controller != null && Controller.IsDecontaminating) || IsDecontaminatingInternal;
#endif
        }
    }

    public static bool IsEnabled
    {
        get
        {
#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9
            return Controller != null && !Controller.smDisableDecontamination;
#elif SERVER_IS_10 || SERVER_IS_11
            return Controller != null && !Controller.disableDecontamination;
#elif SERVER_IS_12 || SERVER_IS_13
            return Controller != null && Controller.DecontaminationOverride != DecontaminationController.DecontaminationStatus.Disabled;
#endif
        }

        set
        {
#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9
            if (Controller != null)
            {
                Controller.smDisableDecontamination = !value;
            }
#elif SERVER_IS_10 || SERVER_IS_11
            if (Controller != null)
            {
                Controller.disableDecontamination = !value;
                if (!value)
                {
                    Controller.NetworkRoundStartTime = -1.0;
                }
                else if (Controller.RoundStartTime <= 0.0 && Round.IsStarted)
                {
                    Controller.NetworkRoundStartTime = NetworkTime.time;
                    Controller._stopUpdating = false;
                }
            }
#elif SERVER_IS_12 || SERVER_IS_13
            if (Controller != null)
            {
                Controller.NetworkDecontaminationOverride = value
                    ? DecontaminationController.DecontaminationStatus.None
                    : DecontaminationController.DecontaminationStatus.Disabled;
            }
#endif
        }
    }

    public static bool IsDisabled
    {
        get => !IsEnabled;
        set => IsEnabled = !value;
    }

    public static float ElapsedTime
    {
        get
        {
#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9
            return Controller != null ? Controller.time : 0f;
#elif SERVER_IS_10 || SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
            return Controller != null && Controller.RoundStartTime > 0.0 ? (float)DecontaminationController.GetServerTime : 0f;
#endif
        }

        set
        {
#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9
            if (Controller != null)
            {
                Controller.time = value;
            }
#elif SERVER_IS_10 || SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
            if (Controller != null && Controller.RoundStartTime > 0.0)
            {
                Controller.TimeOffset = value - (float)(NetworkTime.time - Controller.RoundStartTime);
            }
#endif
        }
    }

    public static int CurrentPhase
    {
        get
        {
#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8
            return Controller != null ? Controller.curAnm : 0;
#elif SERVER_IS_9
            return Controller != null ? Controller._curAnm : 0;
#elif SERVER_IS_10 || SERVER_IS_11 || SERVER_IS_12 || SERVER_IS_13
            return Controller != null ? Controller._nextPhase : 0;
#endif
        }
    }

    public static void ForceDecontamination()
    {
#if SERVER_IS_5
        DecontaminationLCZ ctrl = Controller;
        if (ctrl != null && ctrl.announcements != null && ctrl.announcements.Count > 0)
        {
            int lastIdx = ctrl.announcements.Count - 1;
            ctrl.curAnm = ctrl.announcements.Count;
            ctrl.CallRpcPlayAnnouncement(lastIdx, true);
            ctrl.StartCoroutine(ctrl.KillPlayersInLCZ());
        }
#elif SERVER_IS_6
        DecontaminationLCZ ctrl = Controller;
        if (ctrl != null && ctrl.announcements != null && ctrl.announcements.Count > 0)
        {
            int lastIdx = ctrl.announcements.Count - 1;
            ctrl.curAnm = ctrl.announcements.Count;
            ctrl.CallRpcPlayAnnouncement(lastIdx, true);
            MEC.Timing.RunCoroutine(ctrl._KillPlayersInLCZ(), MEC.Segment.FixedUpdate);
        }
#elif SERVER_IS_7 || SERVER_IS_8
        DecontaminationLCZ ctrl = Controller;
        if (ctrl != null && ctrl.announcements != null && ctrl.announcements.Count > 0)
        {
            int lastIdx = ctrl.announcements.Count - 1;
            ctrl.curAnm = ctrl.announcements.Count;
            ctrl.CallRpcPlayAnnouncement(lastIdx, true);
        }
#elif SERVER_IS_9
        DecontaminationLCZ ctrl = Controller;
        if (ctrl != null && ctrl.announcements != null && ctrl.announcements.Count > 0)
        {
            int lastIdx = ctrl.announcements.Count - 1;
            ctrl._curAnm = ctrl.announcements.Count;
            ctrl.RpcPlayAnnouncement(lastIdx, true);
            ctrl.CallRpcPlayAnnouncement(lastIdx, true);
        }
#elif SERVER_IS_10 || SERVER_IS_11
        Controller?.FinishDecontamination();
#elif SERVER_IS_12 || SERVER_IS_13
        Controller?.ForceDecontamination();
#endif
    }

    public static void Start() => ForceDecontamination();

    public static void Enable() => IsEnabled = true;

    public static void Disable() => IsEnabled = false;

    internal static void OnWaitingForPlayers()
    {
        IsDecontaminatingInternal = false;
#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8 || SERVER_IS_9
        cachedController = null;
#endif
    }
}
