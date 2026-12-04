using System;
using System.Collections.Generic;

using LegacyLab.API.Enums;

namespace LegacyLab.API.Features.Wrappers;

/// <summary>
/// Reserved slots (v7+): who may join a full server. v7-v8 reserve slots by IP address (or SteamID64) in
/// <c>Reserved Slots.txt</c>; v9+ by user id in <c>UserIDReservedSlots.txt</c>.
/// </summary>
/// <remarks>
/// <para>
/// Besides the game's file, a slot is granted to ids added with <see cref="Grant"/> (kept until the server restarts
/// or <see cref="Revoke"/>) and to whoever a <c>PlayerEvents.PlayerCheckingReservedSlot</c> handler lets in.
/// </para>
/// <para>
/// Having a reserved slot only lets a client use the extra places, whose number is the <c>reserved_slots</c> config
/// (by default the number of entries in the game's file, so 0 with an empty file). Set <see cref="Capacity"/> (v9+)
/// or <c>reserved_slots</c> above 0 when slots are granted at runtime. On v12+ <c>BypassLimit</c> lets a client in
/// even when the extra places are taken.
/// </para>
/// </remarks>
public static class ReservedSlots
{
    private static readonly HashSet<string> Granted = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// Gets a value indicating whether the running game version has reserved slots.
    /// </summary>
    public static bool IsSupported => VersionSupport.IsSupported(GameFeature.ReservedSlots);

    /// <summary>
    /// Gets or sets the number of extra places for clients with a reserved slot (v9+; on v7-v8 only the
    /// <c>reserved_slots</c> config at startup decides it). Takes effect for the next connection.
    /// </summary>
    public static int Capacity
    {
        get
        {
#if SERVER_GE_9
            return CustomNetworkManager.reservedSlots;
#elif SERVER_GE_7
            return NetworkManagerReservedSlots();
#else
            return 0;
#endif
        }

        set
        {
#if SERVER_GE_9
            CustomNetworkManager.reservedSlots = value < 0 ? 0 : value;
#else
            VersionSupport.Report(GameFeature.ReservedSlotCapacity, "ReservedSlots.Capacity (set)");
#endif
        }
    }

    /// <summary>
    /// Gives an id a reserved slot until the server restarts. On v7-v8 pass the IP address; on v9+ the user id.
    /// </summary>
    /// <param name="id">The user id or IP address.</param>
    /// <returns><see langword="true"/> if it was not granted yet.</returns>
    public static bool Grant(string id)
    {
#if SERVER_GE_7
        id = Normalize(id);
        if (id.Length == 0)
            return false;

        lock (Granted)
            return Granted.Add(id);
#else
        return VersionSupport.Report(GameFeature.ReservedSlots, "ReservedSlots.Grant");
#endif
    }

    /// <summary>
    /// Takes back a slot given with <see cref="Grant"/>. Entries in the game's file stay.
    /// </summary>
    /// <param name="id">The user id or IP address.</param>
    /// <returns><see langword="true"/> if it was granted.</returns>
    public static bool Revoke(string id)
    {
        id = Normalize(id);
        lock (Granted)
            return id.Length > 0 && Granted.Remove(id);
    }

    /// <summary>
    /// Gets the ids given a slot with <see cref="Grant"/>.
    /// </summary>
    /// <returns>A copy of the list.</returns>
    public static List<string> GetGranted()
    {
        lock (Granted)
            return new List<string>(Granted);
    }

    /// <summary>
    /// Determines whether an id has a reserved slot in the game's file or through <see cref="Grant"/> (event handlers
    /// are not asked).
    /// </summary>
    /// <param name="id">The user id (v9+) or the IP address / SteamID64 (v7-v8).</param>
    /// <returns><see langword="true"/> if it has one.</returns>
    public static bool Has(string id)
    {
        if (IsGranted(id))
            return true;

#if SERVER_IS_7 || SERVER_IS_8
        id = id?.Trim();
        return !string.IsNullOrEmpty(id) && (global::ReservedSlot.ContainsSteamID(id) || InFileByIp(id));
#elif SERVER_GE_9
        id = Normalize(id);
        return id.Length > 0 && global::ReservedSlot.Users.Contains(id);
#else
        return false;
#endif
    }

    /// <summary>
    /// Re-reads the game's reserved slot file (v9+; v7-v8 read it on every check).
    /// </summary>
    public static void Reload()
    {
#if SERVER_GE_9
        global::ReservedSlot.Reload();
#endif
    }

    internal static bool IsGranted(string id)
    {
        id = Normalize(id);
        if (id.Length == 0)
            return false;

        lock (Granted)
            return Granted.Contains(id);
    }

    private static string Normalize(string id)
    {
        if (string.IsNullOrEmpty(id))
            return string.Empty;

        id = id.Trim();
#if SERVER_GE_9
        return Permissions.NormalizeUserId(id);
#else
        return id;
#endif
    }

#if SERVER_IS_7 || SERVER_IS_8
    private static int NetworkManagerReservedSlots()
    {
        CustomNetworkManager manager = UnityEngine.Object.FindObjectOfType<CustomNetworkManager>();
        return manager != null ? manager.reservedSlots : 0;
    }

    // ContainsIP is patched to consult Grant() and the event; the file check below avoids that.
    private static bool InFileByIp(string ip)
    {
        string trimmed = global::ReservedSlot.TrimIPAddress(ip);
        foreach (global::ReservedSlot slot in global::ReservedSlot.GetSlots())
        {
            if (slot.IP == trimmed)
                return true;
        }

        return false;
    }
#endif
}
