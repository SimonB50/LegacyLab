using System;
using System.Collections.Generic;

using UnityEngine;

#if SERVER_GE_11
using GeneratorBase = MapGeneration.Distributors.Scp079Generator;
#elif SERVER_GE_8
using GeneratorBase = global::Generator079;
#endif

namespace LegacyLab.API.Features.Wrappers;

/// <summary>
/// An SCP-079 generator. Generators exist from v8; on v5-v7 <see cref="List"/> is empty and
/// <see cref="IsSupported"/> is <see langword="false"/>.
/// </summary>
/// <remarks>
/// v8-v10 generators are activated by inserting a tablet; v11+ by pulling a lever. "Activating" means the tablet is
/// inserted (v8-v10) or the lever is pulled (v11+) and the generator is counting down.
/// </remarks>
public class Generator : IEquatable<Generator>
{
#if SERVER_GE_8 && SERVER_LE_10
    // Seconds between generators finished through Engage(). Each generator counts the engaged ones when it finishes,
    // so several finishing in the same frame would all announce "5 out of 5" and start the overcharge several times.
    private const float EngageSpacing = 3f;
#endif

#if SERVER_GE_8
    private static readonly Dictionary<GeneratorBase, Generator> Cache = new();
#endif

#if SERVER_GE_8 && SERVER_LE_10
    private static float _lastEngageFinish;
#endif

#if SERVER_GE_8

    internal Generator(GeneratorBase generator)
    {
        Base = generator;
    }

    public GeneratorBase Base { get; }
#endif

    /// <summary>
    /// Gets whether the running game version has generators (v8+).
    /// </summary>
    public static bool IsSupported
    {
        get
        {
#if SERVER_GE_8
            return true;
#else
            return false;
#endif
        }
    }

    /// <summary>
    /// Gets all generators on the map (empty before v8).
    /// </summary>
    public static List<Generator> List
    {
        get
        {
            List<Generator> list = new();
#if SERVER_GE_8
            foreach (GeneratorBase generator in UnityEngine.Object.FindObjectsOfType<GeneratorBase>())
            {
                if (generator != null)
                    list.Add(Get(generator));
            }
#endif
            return list;
        }
    }

    /// <summary>
    /// Gets how many generators are engaged (finished).
    /// </summary>
    public static int EngagedCount
    {
        get
        {
            int count = 0;
            foreach (Generator generator in List)
            {
                if (generator.IsEngaged)
                    count++;
            }

            return count;
        }
    }

    public GameObject GameObject
    {
        get
        {
#if SERVER_GE_8
            return Base != null ? Base.gameObject : null;
#else
            return null;
#endif
        }
    }

    public Vector3 Position => GameObject != null ? GameObject.transform.position : Vector3.zero;

    public float PositionX => Position.x;

    public float PositionY => Position.y;

    public float PositionZ => Position.z;

    public Room Room => GameObject != null ? Room.GetByPosition(Position) : null;

    /// <summary>
    /// Gets or sets whether the generator's door is open.
    /// </summary>
    public bool IsOpen
    {
        get
        {
#if SERVER_GE_11
            return Base != null && Base.HasFlag(Base._flags, GeneratorBase.GeneratorFlags.Open);
#elif SERVER_GE_8
            return Base != null && Base.isDoorOpen;
#else
            return false;
#endif
        }

        set
        {
#if SERVER_GE_11
            if (Base != null)
                Base.ServerSetFlag(GeneratorBase.GeneratorFlags.Open, value);
#elif SERVER_GE_8
            if (Base != null)
                Base.NetworkisDoorOpen = value;
#endif
        }
    }

    /// <summary>
    /// Gets or sets whether the generator's door is unlocked (no keycard needed to open it).
    /// </summary>
    public bool IsUnlocked
    {
        get
        {
#if SERVER_GE_11
            return Base != null && Base.HasFlag(Base._flags, GeneratorBase.GeneratorFlags.Unlocked);
#elif SERVER_GE_8
            return Base != null && Base.isDoorUnlocked;
#else
            return false;
#endif
        }

        set
        {
#if SERVER_GE_11
            if (Base != null)
                Base.ServerSetFlag(GeneratorBase.GeneratorFlags.Unlocked, value);
#elif SERVER_GE_8
            if (Base != null)
                Base.NetworkisDoorUnlocked = value;
#endif
        }
    }

    /// <summary>
    /// Gets or sets whether the generator is counting down (v8-v10: tablet inserted; v11+: lever pulled).
    /// </summary>
    /// <remarks>
    /// v8-v10: turning it on inserts a tablet without taking one from a player; turning it off ejects the tablet as a
    /// pickup, like the cancel button. Has no effect on an engaged generator.
    /// </remarks>
    public bool IsActivating
    {
        get
        {
#if SERVER_GE_11
            return Base != null && Base.Activating;
#elif SERVER_GE_8
            return Base != null && Base.isTabletConnected && Base.remainingPowerup > 0f;
#else
            return false;
#endif
        }

        set
        {
            if (IsEngaged)
                return;

#if SERVER_GE_11
            if (Base == null)
                return;

            Base.Activating = value;
            if (value)
                Base._leverStopwatch.Restart();
#elif SERVER_GE_8
            if (Base == null)
                return;

            if (value)
                Base.NetworkisTabletConnected = true;
            else
                Base.EjectTablet();
#endif
        }
    }

    /// <summary>
    /// Gets whether the generator finished its countdown.
    /// </summary>
    public bool IsEngaged
    {
        get
        {
#if SERVER_GE_11
            return Base != null && Base.Engaged;
#elif SERVER_GE_8
            return Base != null && Base.remainingPowerup <= 0f;
#else
            return false;
#endif
        }
    }

    /// <summary>
    /// Gets or sets the seconds left until the generator engages. v8-v10 count down only while a tablet is inserted;
    /// v11+ only while activating.
    /// </summary>
    public float TimeLeft
    {
        get
        {
#if SERVER_GE_11
            return Base != null ? Mathf.Max(0f, Base._totalActivationTime - Base._currentTime) : 0f;
#elif SERVER_GE_8
            return Base != null ? Mathf.Max(0f, Base.remainingPowerup) : 0f;
#else
            return 0f;
#endif
        }

        set
        {
            if (IsEngaged)
                return;

#if SERVER_GE_11
            if (Base != null)
                Base._currentTime = Mathf.Clamp(Base._totalActivationTime - value, 0f, Base._totalActivationTime);
#elif SERVER_GE_8
            // Keep it above 0: reaching 0 is what the game's own countdown uses to engage (CASSIE, tablet ejection).
            if (Base != null)
                Base.NetworkremainingPowerup = Mathf.Clamp(value, 0.01f, Base.startDuration);
#endif
        }
    }

    /// <summary>
    /// Gets the total countdown time of the generator in seconds.
    /// </summary>
    public float ActivationTime
    {
        get
        {
#if SERVER_GE_11
            return Base != null ? Base._totalActivationTime : 0f;
#elif SERVER_GE_8
            return Base != null ? Base.startDuration : 0f;
#else
            return 0f;
#endif
        }
    }

    public static bool operator ==(Generator left, Generator right) => Equals(left, right);

    public static bool operator !=(Generator left, Generator right) => !Equals(left, right);

#if SERVER_GE_8
    public static Generator Get(GeneratorBase generator)
    {
        if (generator == null)
            return null;

        if (Cache.TryGetValue(generator, out Generator cached))
            return cached;

        Generator wrapper = new(generator);
        Cache[generator] = wrapper;
        return wrapper;
    }
#endif

    /// <summary>
    /// Gets the generator closest to a position, within <paramref name="maxDistance"/>.
    /// </summary>
    public static Generator GetClosest(Vector3 position, float maxDistance = 5f)
    {
        Generator best = null;
        float bestDistance = maxDistance;
        foreach (Generator generator in List)
        {
            float distance = Vector3.Distance(generator.Position, position);
            if (distance <= bestDistance)
            {
                best = generator;
                bestDistance = distance;
            }
        }

        return best;
    }

    public static Generator GetClosest(float x, float y, float z, float maxDistance = 5f) => GetClosest(new Vector3(x, y, z), maxDistance);

    public static void ClearCache()
    {
#if SERVER_GE_8
        Cache.Clear();
#endif
    }

    /// <summary>
    /// Finishes the generator the way the game does (counts towards SCP-079's recontainment, CASSIE announces it).
    /// v11+: engages immediately. v8-v10: unlocks and opens it, inserts a tablet and lets the last second run out
    /// (about 2 s, the tablet is ejected at the end like after a normal activation); several generators engaged at
    /// once finish 3 s apart, so each is announced once (1/5, 2/5, ...) and the overcharge starts once.
    /// </summary>
    /// <returns>Whether the generator exists and was not engaged yet.</returns>
    public bool Engage()
    {
        if (!IsSupported || GameObject == null || IsEngaged)
            return false;

#if SERVER_GE_11
        Base._currentTime = Base._totalActivationTime;
        Base.Engaged = true;
        Base.Activating = false;
#elif SERVER_GE_8
        Base.NetworkisDoorUnlocked = true;
        Base.NetworkisDoorOpen = true;
        Base.NetworkisTabletConnected = true;

        // Finish at least EngageSpacing after the previous Engage() (the tablet animation adds up to 1 s on top).
        float now = Time.time;
        float finishAt = Mathf.Max(now + 1f, _lastEngageFinish + EngageSpacing);
        _lastEngageFinish = finishAt;
        Base.NetworkremainingPowerup = Mathf.Clamp(finishAt - now, 0.01f, Base.startDuration);
#endif
        return true;
    }

    public bool Equals(Generator other)
    {
        if (ReferenceEquals(null, other))
            return false;

        return ReferenceEquals(this, other) || (GameObject != null && GameObject == other.GameObject);
    }

    public override bool Equals(object obj) => obj is Generator other && Equals(other);

    public override int GetHashCode() => GameObject != null ? GameObject.GetHashCode() : 0;
}
