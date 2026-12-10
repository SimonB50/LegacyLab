using System;
using System.Collections.Generic;

using LegacyLab.API.Enums;
using UnityEngine;

namespace LegacyLab.API.Features.Wrappers;

/// <summary>
/// Cross-version wrapper and manager for SCP-914 (The Clockworks).
/// Provides unified control over knob settings, refining modes, activation, booth queries, and recipe lookups across v5-v13.
/// </summary>
public static class Scp914
{
#if SERVER_LE_8
    private static Scp914Mode customConfigMode = Scp914Mode.DroppedAndPlayerTeleport;
#endif

#if SERVER_GE_11
    private static global::Scp914.Scp914Controller cachedController;
#endif

    private static bool customIsLocked;

    /// <summary>
    /// Gets the native SCP-914 controller component for the current game version.
    /// </summary>
#if SERVER_LE_8
    public static global::Scp914 Controller => global::Scp914.singleton;
#elif SERVER_GE_9 && SERVER_LE_10
    public static global::Scp914.Scp914Machine Controller => global::Scp914.Scp914Machine.singleton;
#elif SERVER_IS_11
    public static global::Scp914.Scp914Controller Controller
    {
        get
        {
            if (cachedController == null)
            {
                cachedController = UnityEngine.Object.FindObjectOfType<global::Scp914.Scp914Controller>();
            }

            return cachedController;
        }
    }
#elif SERVER_GE_12
    public static global::Scp914.Scp914Controller Controller
    {
        get
        {
            if (global::Scp914.Scp914Controller.Singleton != null)
            {
                return global::Scp914.Scp914Controller.Singleton;
            }

            if (cachedController == null)
            {
                cachedController = UnityEngine.Object.FindObjectOfType<global::Scp914.Scp914Controller>();
            }

            return cachedController;
        }
    }
#endif

    /// <summary>
    /// Gets the <see cref="UnityEngine.GameObject"/> of SCP-914.
    /// </summary>
    public static GameObject GameObject => Controller != null ? Controller.gameObject : null;

    /// <summary>
    /// Gets the <see cref="UnityEngine.Transform"/> of SCP-914.
    /// </summary>
    public static Transform Transform => Controller != null ? Controller.transform : null;

    /// <summary>
    /// Gets or sets the current SCP-914 knob setting, automatically synchronizing it to clients.
    /// </summary>
    public static Scp914KnobSetting KnobStatus
    {
        get
        {
            if (Controller == null)
            {
                return Scp914KnobSetting.Rough;
            }

#if SERVER_LE_8
            return (Scp914KnobSetting)Mathf.Clamp(Controller.knobStatus, 0, 4);
#elif SERVER_GE_9 && SERVER_LE_10
            return (Scp914KnobSetting)Controller.knobState;
#elif SERVER_GE_11
            return (Scp914KnobSetting)Controller.Network_knobSetting;
#endif
        }

        set
        {
            if (Controller == null)
            {
                return;
            }

#if SERVER_LE_8
            Controller.NetworkknobStatus = (int)value;
#elif SERVER_GE_9 && SERVER_LE_10
            Controller.NetworkknobState = (global::Scp914.Scp914Knob)value;
#elif SERVER_GE_11
            Controller.Network_knobSetting = (global::Scp914.Scp914KnobSetting)value;
            Controller.RpcPlaySound(0);
#endif
        }
    }

    /// <summary>
    /// Gets or sets the SCP-914 upgrading behavior mode.
    /// </summary>
    public static Scp914Mode ConfigMode
    {
        get
        {
#if SERVER_LE_8
            return customConfigMode;
#elif SERVER_GE_9 && SERVER_LE_10
            return Controller?.configMode != null
                ? (Scp914Mode)Controller.configMode.Value
                : Scp914Mode.DroppedAndPlayerTeleport;
#elif SERVER_GE_14
            return Controller?.ConfigMode != null
                ? (Scp914Mode)Controller.ConfigMode.Value
                : Scp914Mode.DroppedAndPlayerTeleport;
#elif SERVER_GE_11
            return Controller?._configMode != null
                ? (Scp914Mode)Controller._configMode.Value
                : Scp914Mode.DroppedAndPlayerTeleport;
#endif
        }

        set
        {
#if SERVER_LE_8
            customConfigMode = value;
#elif SERVER_GE_9 && SERVER_LE_10
            if (Controller?.configMode != null)
            {
                Controller.configMode.Value = (global::Scp914.Scp914Mode)value;
            }
#elif SERVER_GE_14
            if (Controller?.ConfigMode != null)
            {
                Controller.ConfigMode.Value = (global::Scp914.Scp914Mode)value;
            }
#elif SERVER_GE_11
            if (Controller?._configMode != null)
            {
                Controller._configMode.Value = (global::Scp914.Scp914Mode)value;
            }
#endif
        }
    }

    /// <summary>
    /// Gets a value indicating whether SCP-914 is currently refining items.
    /// </summary>
    public static bool IsWorking =>
#if SERVER_LE_10
        Controller != null && Controller.working;
#elif SERVER_GE_14
        Controller != null && Controller.IsUpgrading;
#elif SERVER_GE_11
        Controller != null && Controller._isUpgrading;
#endif

    /// <summary>
    /// Gets or sets a value indicating whether SCP-914 interactions (knob change and activation) are locked for players.
    /// </summary>
    public static bool IsLocked
    {
        get => customIsLocked;
        set => customIsLocked = value;
    }

    /// <summary>
    /// Gets the transform of the Intake booth.
    /// </summary>
    public static Transform IntakeTransform =>
#if SERVER_LE_8
        Controller != null ? Controller.intake_obj : null;
#elif SERVER_GE_9 && SERVER_LE_10
        Controller != null ? Controller.intake : null;
#elif SERVER_IS_11
        Controller != null ? Controller._intakeChamber : null;
#elif SERVER_GE_12
        Controller != null ? Controller.IntakeChamber : null;
#endif

    /// <summary>
    /// Gets the transform of the Output booth.
    /// </summary>
    public static Transform OutputTransform =>
#if SERVER_LE_8
        Controller != null ? Controller.output_obj : null;
#elif SERVER_GE_9 && SERVER_LE_10
        Controller != null ? Controller.output : null;
#elif SERVER_IS_11
        Controller != null ? Controller._outputChamber : null;
#elif SERVER_GE_12
        Controller != null ? Controller.OutputChamber : null;
#endif

    /// <summary>
    /// Gets the world position of the Intake booth center.
    /// </summary>
    public static Vector3 IntakePosition => IntakeTransform != null ? IntakeTransform.position : Vector3.zero;

    /// <summary>
    /// Gets the world X coordinate of the Intake booth center.
    /// </summary>
    public static float IntakePositionX => IntakePosition.x;

    /// <summary>
    /// Gets the world Y coordinate of the Intake booth center.
    /// </summary>
    public static float IntakePositionY => IntakePosition.y;

    /// <summary>
    /// Gets the world Z coordinate of the Intake booth center.
    /// </summary>
    public static float IntakePositionZ => IntakePosition.z;

    /// <summary>
    /// Gets the world position of the Output booth center.
    /// </summary>
    public static Vector3 OutputPosition => OutputTransform != null ? OutputTransform.position : Vector3.zero;

    /// <summary>
    /// Gets the world X coordinate of the Output booth center.
    /// </summary>
    public static float OutputPositionX => OutputPosition.x;

    /// <summary>
    /// Gets the world Y coordinate of the Output booth center.
    /// </summary>
    public static float OutputPositionY => OutputPosition.y;

    /// <summary>
    /// Gets the world Z coordinate of the Output booth center.
    /// </summary>
    public static float OutputPositionZ => OutputPosition.z;

    /// <summary>
    /// Teleports a player into the SCP-914 Intake chamber.
    /// </summary>
    public static void TeleportToIntake(Player player)
    {
        if (player != null && IntakeTransform != null)
        {
            player.Position = IntakePosition + Vector3.up;
        }
    }

    /// <summary>
    /// Teleports a player into the SCP-914 Output chamber.
    /// </summary>
    public static void TeleportToOutput(Player player)
    {
        if (player != null && OutputTransform != null)
        {
            player.Position = OutputPosition + Vector3.up;
        }
    }

    /// <summary>
    /// Gets the displacement vector from the Intake booth to the Output booth.
    /// </summary>
    public static Vector3 MoveVector => OutputPosition - IntakePosition;

    /// <summary>
    /// Gets the half-extents of the Intake booth overlap box used for detecting items and players.
    /// </summary>
    public static Vector3 IntakeChamberSize
    {
        get
        {
            if (Controller == null)
            {
                return Vector3.zero;
            }

#if SERVER_LE_8
            return Vector3.one * (Controller.colliderSize / 2f);
#elif SERVER_GE_9 && SERVER_LE_10
            return Controller.inputSize / 2f;
#elif SERVER_GE_11
            return Controller.IntakeChamberSize;
#endif
        }
    }

    /// <summary>
    /// Starts the SCP-914 refining cycle as if activated by the start button.
    /// </summary>
    public static void Activate()
    {
        if (Controller == null || IsWorking)
        {
            return;
        }

#if SERVER_LE_8
        GameObject host = PlayerManager.localPlayer != null ? PlayerManager.localPlayer : GameObject.Find("Host");
        global::PlayerInteract pi = host != null ? host.GetComponent<global::PlayerInteract>() : null;
        if (pi != null)
        {
            pi.CallRpcUse914();
        }

        if (!Controller.working)
        {
            Controller.StartRefining();
        }
#elif SERVER_GE_9 && SERVER_LE_10
        double now = Mirror.NetworkTime.time;
        Controller.RpcActivate(now);
        if (!Controller.working)
        {
            Controller.CallRpcActivate(now);
        }
#elif SERVER_GE_14
        Controller.RemainingCooldown = Controller.TotalSequenceTime;
        Controller.IsUpgrading = true;
        Controller._itemsAlreadyUpgraded = false;
        Controller.RpcPlaySound(1);
#elif SERVER_GE_11
        Controller._remainingCooldown = Controller._totalSequenceTime;
        Controller._isUpgrading = true;
        Controller._itemsAlreadyUpgraded = false;
        Controller.RpcPlaySound(1);
#endif
    }

    /// <summary>
    /// Alias for <see cref="Activate"/>.
    /// </summary>
    public static void Start() => Activate();

    /// <summary>
    /// Cycles the SCP-914 knob to the next setting.
    /// </summary>
    public static void ChangeKnobStatus()
    {
        if (Controller == null || IsWorking)
        {
            return;
        }

        Scp914KnobSetting next = (int)KnobStatus + 1 > (int)Scp914KnobSetting.VeryFine
            ? Scp914KnobSetting.Rough
            : KnobStatus + 1;
        KnobStatus = next;
    }

    /// <summary>
    /// Opens the SCP-914 chamber doors.
    /// </summary>
    public static void OpenDoors()
    {
        if (Controller == null)
        {
            return;
        }

#if SERVER_LE_8
        if (Controller.doors != null)
        {
            Controller.doors.localPosition = Vector3.right * 1.74f;
        }
#elif SERVER_GE_9 && SERVER_LE_10
        if (Controller.doors != null)
        {
            Controller.doors.localPosition = Vector3.right * Controller.doorMovementDistance;
        }
#elif SERVER_GE_14
        if (Controller.Doors != null)
        {
            for (int i = 0; i < Controller.Doors.Length; i++)
            {
                if (Controller.Doors[i] != null)
                {
                    Controller.Doors[i].NetworkTargetState = true;
                }
            }
        }
#elif SERVER_GE_11
        if (Controller._doors != null)
        {
            for (int i = 0; i < Controller._doors.Length; i++)
            {
                if (Controller._doors[i] != null)
                {
                    Controller._doors[i].NetworkTargetState = true;
                }
            }
        }
#endif
    }

    /// <summary>
    /// Closes the SCP-914 chamber doors.
    /// </summary>
    public static void CloseDoors()
    {
        if (Controller == null)
        {
            return;
        }

#if SERVER_LE_10
        if (Controller.doors != null)
        {
            Controller.doors.localPosition = Vector3.zero;
        }
#elif SERVER_GE_14
        if (Controller.Doors != null)
        {
            for (int i = 0; i < Controller.Doors.Length; i++)
            {
                if (Controller.Doors[i] != null)
                {
                    Controller.Doors[i].NetworkTargetState = false;
                }
            }
        }
#elif SERVER_GE_11
        if (Controller._doors != null)
        {
            for (int i = 0; i < Controller._doors.Length; i++)
            {
                if (Controller._doors[i] != null)
                {
                    Controller._doors[i].NetworkTargetState = false;
                }
            }
        }
#endif
    }

    /// <summary>
    /// Immediately upgrades all eligible items and players currently inside the Intake chamber without waiting for the animation sequence.
    /// </summary>
    public static void UpgradeNow()
    {
        if (Controller == null)
        {
            return;
        }

#if SERVER_LE_8
        Controller.UpgradeItems();
#elif SERVER_GE_9 && SERVER_LE_10
        Controller.ProcessItems();
#elif SERVER_GE_11
        Events.Patches.Scp914.UpgradingScp914Patch.ExecuteUpgrade(
            MoveVector,
            (global::Scp914.Scp914Mode)ConfigMode,
            (global::Scp914.Scp914KnobSetting)KnobStatus);
#endif
    }

    /// <summary>
    /// Gets all players currently inside the SCP-914 Intake chamber.
    /// </summary>
    public static List<Player> GetPlayersInIntake() => GetPlayersInBox(IntakePosition, IntakeChamberSize);

    /// <summary>
    /// Gets all players currently inside the SCP-914 Output chamber.
    /// </summary>
    public static List<Player> GetPlayersInOutput() => GetPlayersInBox(OutputPosition, IntakeChamberSize);

    /// <summary>
    /// Gets all item pickups currently inside the SCP-914 Intake chamber.
    /// </summary>
    public static List<Pickup> GetPickupsInIntake() => GetPickupsInBox(IntakePosition, IntakeChamberSize);

    /// <summary>
    /// Gets all item pickups currently inside the SCP-914 Output chamber.
    /// </summary>
    public static List<Pickup> GetPickupsInOutput() => GetPickupsInBox(OutputPosition, IntakeChamberSize);

    /// <summary>
    /// Evaluates SCP-914's recipe table for the specified input <see cref="Enums.ItemType"/> and knob setting.
    /// </summary>
    /// <param name="input">The input item type.</param>
    /// <param name="setting">The knob setting to use, or <see langword="null"/> to use <see cref="KnobStatus"/>.</param>
    /// <returns>A randomly selected output <see cref="Enums.ItemType"/> according to the recipe, or <see cref="Enums.ItemType.None"/> if destroyed.</returns>
    public static Enums.ItemType GetOutputItemType(Enums.ItemType input, Scp914KnobSetting? setting = null)
    {
        if (Controller == null || input == null || input == Enums.ItemType.None)
        {
            return Enums.ItemType.None;
        }

        Scp914KnobSetting knob = setting ?? KnobStatus;

#if SERVER_LE_8
        int nativeInput = input.Value;
        if (nativeInput < 0 || Controller.recipes == null || nativeInput >= Controller.recipes.Length)
        {
            return input;
        }

        var recipe = Controller.recipes[nativeInput];
        if (recipe?.outputs == null || (int)knob >= recipe.outputs.Count)
        {
            return input;
        }

        List<int> outputs = recipe.outputs[(int)knob]?.outputs;
        if (outputs == null || outputs.Count == 0)
        {
            return input;
        }

        int chosen = outputs[UnityEngine.Random.Range(0, outputs.Count)];
        return chosen < 0 ? Enums.ItemType.None : Enums.ItemType.Of(chosen);
#elif SERVER_GE_9 && SERVER_LE_10
        global::ItemType nativeInput = input.Value;
        if (nativeInput < global::ItemType.KeycardJanitor ||
            Controller.recipesDict == null ||
            !Controller.recipesDict.TryGetValue(nativeInput, out var knobDict) ||
            !knobDict.TryGetValue((global::Scp914.Scp914Knob)knob, out global::ItemType[] outputs) ||
            outputs == null ||
            outputs.Length == 0)
        {
            return input;
        }

        global::ItemType chosen = outputs[UnityEngine.Random.Range(0, outputs.Length)];
        return chosen < global::ItemType.KeycardJanitor ? Enums.ItemType.None : Enums.ItemType.Of(chosen);
#elif SERVER_GE_11
        global::ItemType nativeItemType = input.Value;
        if (nativeItemType == global::ItemType.None ||
            !InventorySystem.InventoryItemLoader.AvailableItems.TryGetValue(nativeItemType, out var itemBase) ||
            itemBase == null ||
            !itemBase.TryGetComponent<global::Scp914.Processors.Scp914ItemProcessor>(out var processor))
        {
            return input;
        }

        if (processor is global::Scp914.Processors.StandardItemProcessor standardProcessor)
        {
            global::ItemType chosen = standardProcessor.RandomOutput((global::Scp914.Scp914KnobSetting)knob, nativeItemType);
            return chosen == global::ItemType.None ? Enums.ItemType.None : Enums.ItemType.Of(chosen);
        }

        if (processor is global::Scp914.Processors.FirearmItemProcessor firearmProcessor)
        {
            global::ItemType[] targets = firearmProcessor.GetItems((global::Scp914.Scp914KnobSetting)knob, nativeItemType);
            if (targets == null || targets.Length == 0 || targets[0] == global::ItemType.None)
            {
                return Enums.ItemType.None;
            }

            return Enums.ItemType.Of(targets[0]);
        }

        return input;
#endif
    }

    internal static void OnWaitingForPlayers()
    {
        customIsLocked = false;
#if SERVER_LE_8
        customConfigMode = Scp914Mode.DroppedAndPlayerTeleport;
#elif SERVER_GE_11
        cachedController = null;
#endif
    }

    private static List<Player> GetPlayersInBox(Vector3 center, Vector3 halfExtents)
    {
        var result = new List<Player>();
        if (Controller == null || halfExtents == Vector3.zero)
        {
            return result;
        }

        foreach (Player player in Player.List)
        {
            if (player == null || !player.IsAlive)
            {
                continue;
            }

            if (IsInsideBox(player.Position, center, halfExtents, 1.0f))
            {
                result.Add(player);
            }
        }

        return result;
    }

    private static List<Pickup> GetPickupsInBox(Vector3 center, Vector3 halfExtents)
    {
        var result = new List<Pickup>();
        if (Controller == null || halfExtents == Vector3.zero)
        {
            return result;
        }

        List<Pickup> allPickups = Pickup.List;
        for (int i = 0; i < allPickups.Count; i++)
        {
            Pickup pickup = allPickups[i];
            if (pickup?.Base == null)
            {
                continue;
            }

            if (IsInsideBox(pickup.Position, center, halfExtents, 0.5f))
            {
                result.Add(pickup);
            }
        }

        return result;
    }

    private static bool IsInsideBox(Vector3 position, Vector3 center, Vector3 halfExtents, float extraY)
    {
        return Mathf.Abs(position.x - center.x) <= halfExtents.x + 0.25f &&
               Mathf.Abs(position.y - center.y) <= halfExtents.y + extraY &&
               Mathf.Abs(position.z - center.z) <= halfExtents.z + 0.25f;
    }
}
