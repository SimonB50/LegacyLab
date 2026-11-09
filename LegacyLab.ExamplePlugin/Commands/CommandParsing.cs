using System;
using System.Collections.Generic;
using System.Text;

using LegacyLab.API.Enums;
using LegacyLab.API.Enums.Plugin;
using LegacyLab.API.Events;
using LegacyLab.API.Events.EventArgs.Player;
using LegacyLab.API.Events.Patches.RemoteAdmin;
using LegacyLab.API.Features;
using LegacyLab.API.Features.Wrappers;
using LegacyLab.API.Loader.Plugin;

using Decontamination = LegacyLab.API.Features.Wrappers.Decontamination;
using Door = LegacyLab.API.Features.Wrappers.Door;
using Elevator = LegacyLab.API.Features.Wrappers.Elevator;
using Intercom = LegacyLab.API.Features.Wrappers.Intercom;
using Map = LegacyLab.API.Features.Wrappers.Map;
using Respawn = LegacyLab.API.Features.Wrappers.Respawn;
using Room = LegacyLab.API.Features.Wrappers.Room;
using Round = LegacyLab.API.Features.Wrappers.Round;
using TeslaGate = LegacyLab.API.Features.Wrappers.TeslaGate;
using Warhead = LegacyLab.API.Features.Wrappers.Warhead;

namespace LegacyLab.ExamplePlugin;

public partial class ExamplePlugin
{
    private static bool TryParseMessageAndTime(string[] args, int startIndex, out string message, out float duration)
    {
        message = string.Empty;
        duration = 0f;

        if (args == null || args.Length - startIndex < 2)
            return false;

        string timeToken = args[args.Length - 1];
        if (!float.TryParse(timeToken, out duration) || duration <= 0f)
            return false;

        int msgCount = args.Length - startIndex - 1;
        string[] msgParts = new string[msgCount];
        Array.Copy(args, startIndex, msgParts, 0, msgCount);
        message = string.Join(" ", msgParts).Trim();
        return !string.IsNullOrEmpty(message);
    }

    private static bool TryParseMessageAndTime(string rawReason, out string message, out float duration)
    {
        message = string.Empty;
        duration = 0f;

        if (string.IsNullOrEmpty(rawReason))
            return false;

        string[] parts = rawReason.Trim().Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
        return TryParseMessageAndTime(parts, 0, out message, out duration);
    }

    private static bool TryParseScale(string[] parts, int startIndex, out float sx, out float sy, out float sz)
    {
        sx = 1f;
        sy = 1f;
        sz = 1f;

        if (parts == null || parts.Length <= startIndex)
            return false;

        int remaining = parts.Length - startIndex;
        if (remaining == 1 &&
            float.TryParse(parts[startIndex], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float uniform))
        {
            sx = uniform;
            sy = uniform;
            sz = uniform;
            return true;
        }

        if (remaining >= 3 &&
            float.TryParse(parts[startIndex], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float parsedX) &&
            float.TryParse(parts[startIndex + 1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float parsedY) &&
            float.TryParse(parts[startIndex + 2], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float parsedZ))
        {
            sx = parsedX;
            sy = parsedY;
            sz = parsedZ;
            return true;
        }

        return false;
    }

    /// <summary>
    /// Parses a string into a <see cref="DamageType"/>.
    /// Returns null if the string represents a custom death reason rather than a standard damage type.
    /// </summary>
    /// <param name="typeName">The name of the damage type.</param>
    /// <returns>The matched <see cref="DamageType"/>, or null if custom reason.</returns>
    private static DamageType ParseDamageType(string typeName)
    {
        if (string.IsNullOrEmpty(typeName))
        {
            return DamageType.None;
        }

        switch (typeName.Trim().ToLowerInvariant())
        {
            case "falldown":
            case "fall":
                return DamageType.Falldown;
            case "tesla":
                return DamageType.Tesla;
            case "nuke":
            case "warhead":
                return DamageType.Nuke;
            case "decont":
            case "decontamination":
                return DamageType.Decontamination;
            case "wall":
            case "crushed":
                return DamageType.Wall;
            case "pocket":
            case "pocketdecay":
                return DamageType.Pocket;
            case "bleeding":
            case "bleed":
                return DamageType.Bleeding;
            case "poison":
            case "poisoned":
                return DamageType.Poison;
            case "asphyxiation":
                return DamageType.Asphyxiation;
            case "scp207":
            case "cola":
                return DamageType.Scp207;
            case "severedhands":
            case "hands":
                return DamageType.SeveredHands;
            case "hypothermia":
                return DamageType.Hypothermia;
            case "microhid":
            case "hid":
                return DamageType.MicroHid;
            case "grenade":
            case "explosion":
                return DamageType.Grenade;
            case "scp049":
                return DamageType.Scp049;
            case "scp0492":
            case "zombie":
                return DamageType.Scp0492;
            case "scp096":
                return DamageType.Scp096;
            case "scp173":
                return DamageType.Scp173;
            case "scp939":
                return DamageType.Scp939;
            case "recontainment":
            case "contain":
                return DamageType.Recontainment;
            case "lure":
                return DamageType.Lure;
            case "com15":
                return DamageType.Com15;
            case "e11":
            case "e11standardrifle":
                return DamageType.E11StandardRifle;
            case "logicer":
                return DamageType.Logicer;
            case "usp":
            case "revolver":
                return DamageType.Usp;
            case "p90":
            case "crossvec":
                return DamageType.P90;
            case "shotgun":
                return DamageType.Shotgun;
            case "disruptor":
                return DamageType.Disruptor;
            case "none":
                return DamageType.None;
            default:
                return null;
        }
    }

    private static bool TryParseEnum<TEnum>(string value, out TEnum result)
        where TEnum : struct
    {
        result = default;
        if (string.IsNullOrEmpty(value))
        {
            return false;
        }

        try
        {
            result = (TEnum)Enum.Parse(typeof(TEnum), value, true);
            return Enum.IsDefined(typeof(TEnum), result);
        }
        catch
        {
            return false;
        }
    }
}
