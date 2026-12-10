using System;
using System.Collections.Generic;

using LegacyLab.API.Enums;

#if SERVER_GE_12
using EffectBase = CustomPlayerEffects.StatusEffectBase;
#elif SERVER_GE_10
using EffectBase = CustomPlayerEffects.PlayerEffect;
#elif SERVER_IS_9
using EffectBase = global::PlayerEffect;
#endif

namespace LegacyLab.API.Features.Wrappers;

/// <summary>
/// Status effects. They exist from v9; v5-v8 have none (<see cref="SupportsEffects"/> = <see langword="false"/>,
/// lists are empty and enabling logs a warning once). Each version has its own set of effects, see
/// <see cref="EffectType"/>.
/// </summary>
public partial class Player
{
#if SERVER_GE_9
    private PlayerEffectsController _effectsController;
#endif

    /// <summary>
    /// Gets whether the running game version has status effects (v9+).
    /// </summary>
    public static bool SupportsEffects => VersionSupport.IsSupported(GameFeature.StatusEffects);

    /// <summary>
    /// Gets all effects the player can have on this game version (enabled or not).
    /// </summary>
    public List<StatusEffect> Effects
    {
        get
        {
            List<StatusEffect> list = new();
#if SERVER_GE_9
            foreach (EffectBase effect in RawEffects())
            {
                if (effect != null)
                    list.Add(new StatusEffect(this, effect));
            }
#endif
            return list;
        }
    }

    /// <summary>
    /// Gets the effects that are currently enabled.
    /// </summary>
    public List<StatusEffect> ActiveEffects
    {
        get
        {
            List<StatusEffect> list = Effects;
            list.RemoveAll(e => !e.IsEnabled);
            return list;
        }
    }

    /// <summary>
    /// Gets an effect, or <see langword="null"/> if it does not exist on this game version.
    /// </summary>
    public StatusEffect GetEffect(EffectType type)
    {
        if (type == EffectType.None)
            return null;

        foreach (StatusEffect effect in Effects)
        {
            if (effect.Type == type)
                return effect;
        }

        return null;
    }

    /// <summary>
    /// Gets an effect by its <see cref="EffectType"/> name or the game's class name (case-insensitive), or
    /// <see langword="null"/> if not found.
    /// </summary>
    public StatusEffect GetEffect(string name)
    {
        if (string.IsNullOrEmpty(name))
            return null;

        EffectType type = ParseEffectType(name);
        foreach (StatusEffect effect in Effects)
        {
            if ((type != EffectType.None && effect.Type == type) || string.Equals(effect.Name, name, StringComparison.OrdinalIgnoreCase))
                return effect;
        }

        return null;
    }

#if SERVER_IS_10
    /// <summary>
    /// Gets a specific <see cref="CustomPlayerEffects.PlayerEffect">status effect</see>.
    /// </summary>
    /// <typeparam name="T">The specified effect that will be looked for.</typeparam>
    /// <returns>The <see cref="CustomPlayerEffects.PlayerEffect"/> instance of <typeparamref name="T"/>, otherwise <see langword="null"/>.</returns>
    public T GetEffect<T>()
        where T : CustomPlayerEffects.PlayerEffect => _effectsController.GetEffect<T>();
#elif SERVER_IS_11
    /// <summary>
    /// Gets a specific <see cref="CustomPlayerEffects.PlayerEffect">status effect</see>.
    /// </summary>
    /// <typeparam name="T">The specified effect that will be looked for.</typeparam>
    /// <returns>The <see cref="CustomPlayerEffects.PlayerEffect"/> instance of <typeparamref name="T"/>, otherwise <see langword="null"/>.</returns>
    public T GetEffect<T>()
        where T : CustomPlayerEffects.PlayerEffect => ReferenceHub.playerEffectsController.GetEffect<T>();
#elif SERVER_GE_12
    /// <summary>
    /// Gets a specific <see cref="CustomPlayerEffects.StatusEffectBase">status effect</see>.
    /// </summary>
    /// <typeparam name="T">The specified effect that will be looked for.</typeparam>
    /// <returns>The <see cref="CustomPlayerEffects.StatusEffectBase"/> instance of <typeparamref name="T"/>, otherwise <see langword="null"/>.</returns>
    public T GetEffect<T>()
        where T : CustomPlayerEffects.StatusEffectBase => ReferenceHub.playerEffectsController.GetEffect<T>();
#endif

    /// <summary>
    /// Gets whether an effect is enabled.
    /// </summary>
    public bool HasEffect(EffectType type) => GetEffect(type)?.IsEnabled ?? false;

    /// <summary>
    /// Enables an effect (keeps its intensity if already enabled).
    /// </summary>
    /// <param name="type">The effect.</param>
    /// <param name="duration">Seconds until it turns off; 0 = no limit (v9: ignored, no durations).</param>
    /// <param name="addDuration">Whether to add to the time left if the effect already has one.</param>
    /// <returns>Whether the effect exists and is enabled afterwards (the game or a plugin may block it).</returns>
    public bool EnableEffect(EffectType type, float duration = 0f, bool addDuration = false)
    {
        StatusEffect effect = GetEffect(type);
        if (effect == null)
            return EffectMissing(type);

        return SetEffect(effect, Math.Max(effect.Intensity, (byte)1), duration, addDuration);
    }

    /// <summary>
    /// Sets an effect's intensity (0 disables it) and duration.
    /// </summary>
    /// <param name="type">The effect.</param>
    /// <param name="intensity">The intensity (v9: 0 or anything above for on).</param>
    /// <param name="duration">Seconds until it turns off; 0 = no limit (v9: ignored).</param>
    /// <param name="addDuration">Whether to add to the time left if the effect already has one.</param>
    /// <returns>Whether the effect exists and has the requested on/off state afterwards.</returns>
    public bool SetEffect(EffectType type, byte intensity, float duration = 0f, bool addDuration = false)
    {
        StatusEffect effect = GetEffect(type);
        return effect != null ? SetEffect(effect, intensity, duration, addDuration) : EffectMissing(type);
    }

    /// <summary>
    /// Disables an effect.
    /// </summary>
    /// <returns>Whether the effect exists on this game version.</returns>
    public bool DisableEffect(EffectType type)
    {
        StatusEffect effect = GetEffect(type);
        effect?.Disable();
        return effect != null;
    }

    /// <summary>
    /// Disables all effects of the player.
    /// </summary>
    public void DisableAllEffects()
    {
        foreach (StatusEffect effect in ActiveEffects)
            effect.Disable();
    }

    internal static EffectType ParseEffectType(string name)
    {
        if (string.IsNullOrEmpty(name))
            return EffectType.None;

        // Old class names of effects that were renamed later.
        if (string.Equals(name, "Scp268", StringComparison.OrdinalIgnoreCase))
            return EffectType.Invisible;

        if (string.Equals(name, "Amnesia", StringComparison.OrdinalIgnoreCase))
            return EffectType.AmnesiaVision;

        // ...and the other way round: v14 renamed Blinded to Blurred (Blindness is a different, new effect).
        if (string.Equals(name, "Blurred", StringComparison.OrdinalIgnoreCase))
            return EffectType.Blinded;

        // Case-insensitive, so v9-v11 "SinkHole" matches too (no Enum.TryParse on the oldest runtimes).
        foreach (EffectType type in (EffectType[])Enum.GetValues(typeof(EffectType)))
        {
            if (string.Equals(type.ToString(), name, StringComparison.OrdinalIgnoreCase))
                return type;
        }

        return EffectType.None;
    }

    private static bool SetEffect(StatusEffect effect, byte intensity, float duration, bool addDuration)
    {
        effect.Intensity = intensity;
        if (intensity > 0 && effect.IsEnabled && (duration > 0f || !addDuration))
        {
            if (effect.SupportsDuration)
                effect.SetDuration(duration, addDuration);
            else if (duration > 0f)
                VersionSupport.Report(GameFeature.EffectDurations, "StatusEffect durations");
        }

        return effect.IsEnabled == (intensity > 0);
    }

    private static bool EffectMissing(EffectType type)
    {
        if (!SupportsEffects)
            return VersionSupport.Report(GameFeature.StatusEffects, "Player effects");

        return false;
    }

#if SERVER_GE_9
    private IEnumerable<EffectBase> RawEffects()
    {
        if (_effectsController == null)
            _effectsController = GameObject != null ? GameObject.GetComponent<PlayerEffectsController>() : null;

        if (_effectsController == null)
            return Array.Empty<EffectBase>();

#if SERVER_GE_12
        return _effectsController.AllEffects ?? Array.Empty<EffectBase>();
#elif SERVER_GE_10
        return _effectsController.AllEffects.Values;
#else
        return _effectsController.GetAllEffects();
#endif
    }
#endif
}
