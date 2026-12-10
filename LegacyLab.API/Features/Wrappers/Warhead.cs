using UnityEngine;

namespace LegacyLab.API.Features.Wrappers;

public static class Warhead
{
#if SERVER_LE_9
    private static bool customIsLocked;
#endif

    private static AlphaWarheadOutsitePanel cachedOutsitePanel;

    public static AlphaWarheadController Controller =>
#if SERVER_LE_8
        AlphaWarheadController.host;
#elif SERVER_GE_9 && SERVER_LE_11
        AlphaWarheadController.Host;
#elif SERVER_GE_12
        AlphaWarheadController.Singleton;
#endif

    public static AlphaWarheadNukesitePanel NukesitePanel => AlphaWarheadOutsitePanel.nukeside;

    public static AlphaWarheadOutsitePanel OutsitePanel
    {
        get
        {
            if (cachedOutsitePanel == null)
            {
                cachedOutsitePanel = Object.FindObjectOfType<AlphaWarheadOutsitePanel>();
            }

            return cachedOutsitePanel;
        }
    }

    public static bool IsInProgress =>
#if SERVER_LE_11
        Controller != null && Controller.inProgress;
#elif SERVER_GE_12
        AlphaWarheadController.InProgress;
#endif

    public static bool IsDetonated =>
#if SERVER_LE_11
        Controller != null && Controller.detonated;
#elif SERVER_GE_12
        AlphaWarheadController.Detonated;
#endif

    public static float DetonationTimer
    {
#if SERVER_LE_11
        get
        {
            return Controller != null ? Controller.timeToDetonation : 0f;
        }

        set
        {
            if (Controller != null)
            {
                Controller.NetworktimeToDetonation = value;
                Controller.timeToDetonation = value;
            }
        }
#elif SERVER_GE_12
        get
        {
            return AlphaWarheadController.TimeUntilDetonation;
        }

        set
        {
            Controller?.ForceTime(value);
        }
#endif
    }

    public static bool IsLocked
    {
#if SERVER_LE_9
        get => customIsLocked;
        set => customIsLocked = value;
#elif SERVER_GE_10 && SERVER_LE_11
        get
        {
            return Controller != null && Controller._isLocked;
        }

        set
        {
            if (Controller != null)
            {
                Controller._isLocked = value;
            }
        }
#elif SERVER_GE_12
        get
        {
            return Controller != null && Controller.IsLocked;
        }

        set
        {
            if (Controller != null)
            {
                Controller.IsLocked = value;
            }
        }
#endif
    }

    public static bool IsLeverArm
    {
        get
        {
            return NukesitePanel != null && NukesitePanel.enabled;
        }

        set
        {
            if (NukesitePanel != null)
            {
                NukesitePanel.Networkenabled = value;
                NukesitePanel.enabled = value;
            }
        }
    }

    public static bool IsKeycardEntered
    {
        get
        {
#if SERVER_GE_14
            return AlphaWarheadActivationPanel.IsUnlocked;
#else
            return OutsitePanel != null && OutsitePanel.keycardEntered;
#endif
        }

        set
        {
#if SERVER_GE_14
            AlphaWarheadActivationPanel.IsUnlocked = value;
#else
            if (OutsitePanel != null)
            {
                OutsitePanel.NetworkkeycardEntered = value;
                OutsitePanel.keycardEntered = value;
            }
#endif
        }
    }

    public static void Start()
    {
#if SERVER_LE_10
        Controller?.StartDetonation();
#elif SERVER_IS_11
        Controller?.StartDetonation(false, false);
#elif SERVER_GE_12
        Controller?.StartDetonation(false, false, null);
#endif
    }

    public static void Stop()
    {
#if SERVER_LE_6
        Controller?.CancelDetonation();
#elif SERVER_GE_7 && SERVER_LE_11
        Controller?.CancelDetonation(null);
#elif SERVER_GE_12
        Controller?.CancelDetonation();
#endif
    }

    public static void Detonate()
    {
        Controller?.Detonate();
    }

    internal static void OnWaitingForPlayers()
    {
        cachedOutsitePanel = null;
#if SERVER_LE_9
        customIsLocked = false;
#endif
    }
}
