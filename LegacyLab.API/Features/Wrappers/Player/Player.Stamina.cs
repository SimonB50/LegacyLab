using UnityEngine;

#if SERVER_GE_12
using PlayerStatsSystem;
#endif

namespace LegacyLab.API.Features.Wrappers;

/// <summary>
/// Sprint stamina. Exists in the game since v10; v5-v9 have no stamina (sprint is unlimited), so
/// <see cref="SupportsStamina"/> is <see langword="false"/> there and setting it logs a warning once.
/// For unlimited sprint use the game's <c>Invigorated</c> effect (<c>EnableEffect(EffectType.Invigorated)</c>, v10+).
/// </summary>
public partial class Player
{
#if SERVER_GE_10 && SERVER_LE_11
    private FirstPersonController _firstPersonController;
#endif

    /// <summary>
    /// Gets whether the running game version has sprint stamina (v10+).
    /// </summary>
    public static bool SupportsStamina
    {
        get
        {
#if SERVER_GE_10
            return true;
#else
            return false;
#endif
        }
    }

    /// <summary>
    /// Gets or sets the player's stamina in percent (0-100). Always 100 before v10. SCPs do not use stamina, so
    /// changing theirs has no visible effect.
    /// </summary>
    public float Stamina
    {
        get
        {
#if SERVER_GE_12
            StaminaStat stat = StaminaStat;
            return stat != null ? stat.CurValue * 100f : 100f;
#elif SERVER_GE_10
            global::Stamina stamina = StaminaController;
            return stamina != null ? stamina.RemainingStamina * 100f : 100f;
#else
            return 100f;
#endif
        }

        set
        {
            float fraction = Mathf.Clamp01(value / 100f);
#if SERVER_GE_12
            StaminaStat stat = StaminaStat;
            if (stat != null)
                stat.CurValue = fraction;
#elif SERVER_GE_10
            // The game sends the new value to the client on its next update.
            global::Stamina stamina = StaminaController;
            if (stamina != null)
                stamina.RemainingStamina = fraction;
#else
            VersionSupport.Unsupported("Player.Stamina", "v10+");
#endif
        }
    }

#if SERVER_GE_12
    private StaminaStat StaminaStat => PlayerStats != null ? PlayerStats.GetModule<StaminaStat>() : null;
#elif SERVER_GE_10
    private global::Stamina StaminaController
    {
        get
        {
            if (_firstPersonController == null && GameObject != null)
                _firstPersonController = GameObject.GetComponent<FirstPersonController>();

            return _firstPersonController != null ? _firstPersonController.staminaController : null;
        }
    }
#endif
}
