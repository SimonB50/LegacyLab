using System;

using LegacyLab.API.Enums;

using UnityEngine;

#if SERVER_GE_12
using EffectBase = CustomPlayerEffects.StatusEffectBase;
#elif SERVER_GE_10
using EffectBase = CustomPlayerEffects.PlayerEffect;
#elif SERVER_IS_9
using EffectBase = global::PlayerEffect;
#endif

namespace LegacyLab.API.Features.Wrappers;

/// <summary>
/// One status effect of a player. Effects exist from v9; get them with <see cref="Player.GetEffect(EffectType)"/>.
/// <list type="bullet">
/// <item>v9: four effects that are only on or off; <see cref="Intensity"/> is 0/1 and there is no duration.</item>
/// <item>v10+: intensity 0-255 (v12+: capped per effect by <see cref="MaxIntensity"/>) and an optional duration.</item>
/// </list>
/// </summary>
public class StatusEffect : IEquatable<StatusEffect>
{
#if SERVER_GE_9
    internal StatusEffect(Player player, EffectBase effect)
    {
        Player = player;
        Base = effect;
        Name = effect.GetType().Name;
        Type = Player.ParseEffectType(Name);
    }

    public EffectBase Base { get; }
#endif

    /// <summary>
    /// Gets the player that has this effect.
    /// </summary>
    public Player Player { get; }

    /// <summary>
    /// Gets the game's class name of the effect (for example <c>Scp207</c>, <c>SinkHole</c>).
    /// </summary>
    public string Name { get; }

    /// <summary>
    /// Gets the effect type, or <see cref="EffectType.None"/> if the effect is not listed in <see cref="EffectType"/>.
    /// </summary>
    public EffectType Type { get; }

    /// <summary>
    /// Gets or sets whether the effect is active. Enabling keeps the current intensity if it is already above 0.
    /// </summary>
    public bool IsEnabled
    {
        get
        {
            return Intensity > 0;
        }

        set
        {
            if (value != IsEnabled)
                Intensity = value ? (byte)1 : (byte)0;
        }
    }

    /// <summary>
    /// Gets or sets the effect intensity; 0 = disabled. v9 only knows 0 and 1 (anything above 0 enables it).
    /// </summary>
    public byte Intensity
    {
        get
        {
#if SERVER_GE_10
            return Base != null ? Base.Intensity : (byte)0;
#elif SERVER_IS_9
            return Base != null && Base.Enabled ? (byte)1 : (byte)0;
#else
            return 0;
#endif
        }

        set
        {
#if SERVER_GE_11
            if (Base != null)
                Base.Intensity = value;
#elif SERVER_IS_10
            if (Base == null)
                return;

            if (value == 0)
                Base.ServerDisable();
            else
                Base.ServerChangeIntensity(value);
#elif SERVER_IS_9
            if (Base == null)
                return;

            if (value == 0)
                Base.ServerDisable();
            else
                Base.ServerEnable();
#endif
        }
    }

    /// <summary>
    /// Gets the highest intensity the effect accepts (v9: 1; v10-v11: 255; v12+: per effect).
    /// </summary>
    public byte MaxIntensity
    {
        get
        {
#if SERVER_GE_12
            return Base != null ? Base.MaxIntensity : byte.MaxValue;
#elif SERVER_IS_9
            return 1;
#else
            return byte.MaxValue;
#endif
        }
    }

    /// <summary>
    /// Gets whether this game version supports effect durations (v10+).
    /// </summary>
    public bool SupportsDuration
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
    /// Gets or sets the seconds left until the effect turns off by itself; 0 = no time limit. Setting it does not
    /// enable the effect. Always 0 on v9 (no durations).
    /// </summary>
    public float TimeLeft
    {
        get
        {
#if SERVER_GE_12
            return Base != null && Base.Duration > 0f ? Base.TimeLeft : 0f;
#elif SERVER_GE_10
            return Base != null ? Mathf.Max(0f, Base.Duration) : 0f;
#else
            return 0f;
#endif
        }

        set
        {
            SetDuration(value, false);
        }
    }

    public static bool operator ==(StatusEffect left, StatusEffect right) => Equals(left, right);

    public static bool operator !=(StatusEffect left, StatusEffect right) => !Equals(left, right);

    /// <summary>
    /// Sets or extends the time left (see <see cref="TimeLeft"/>).
    /// </summary>
    /// <param name="seconds">The duration; 0 removes the time limit.</param>
    /// <param name="add">Whether to add to the time left instead of replacing it (ignored if there is no limit).</param>
    /// <returns>Whether durations are supported (v10+).</returns>
    public bool SetDuration(float seconds, bool add)
    {
#if SERVER_GE_10
        if (Base == null)
            return false;

        seconds = Mathf.Max(0f, seconds);
#if SERVER_GE_12
        Base.ServerChangeDuration(seconds, add && Base.Duration > 0f);
#elif SERVER_IS_11
        Base.ServerChangeDuration(add && Base.Duration > 0f ? Base.Duration + seconds : seconds, false);
#else
        Base.ServerChangeDuration(seconds, add);
#endif
        return true;
#else
        return seconds <= 0f || VersionSupport.Unsupported("StatusEffect durations", "v10+");
#endif
    }

    /// <summary>
    /// Turns the effect off.
    /// </summary>
    public void Disable() => Intensity = 0;

    public bool Equals(StatusEffect other)
    {
#if SERVER_GE_9
        return !ReferenceEquals(null, other) && (ReferenceEquals(this, other) || ReferenceEquals(Base, other.Base));
#else
        return ReferenceEquals(this, other);
#endif
    }

    public override bool Equals(object obj) => obj is StatusEffect other && Equals(other);

    public override int GetHashCode()
    {
#if SERVER_GE_9
        return Base != null ? Base.GetHashCode() : 0;
#else
        return 0;
#endif
    }

    public override string ToString() => $"{Name} (intensity {Intensity}, time left {TimeLeft:0.0} s)";
}
