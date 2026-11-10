using System;
using System.Collections.Generic;
using System.Text;

using LegacyLab.API.Enums;
using LegacyLab.API.Enums.Plugin;
using LegacyLab.API.Events;
using LegacyLab.API.Events.EventArgs.Player;
using LegacyLab.API.Events.Patches.RemoteAdmin;
using LegacyLab.API.Features;
using LegacyLab.API.Features.Commands;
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
    /// <summary>
    /// Custom Remote Admin command demonstrating the universal Inventory and Ammo API across v5–v13.
    /// <para>
    /// Usage: INV &lt;PlayerId&gt; [list|give &lt;Item&gt;|clear|drop|loadout]
    /// </para>
    /// </summary>
    /// <param name="context">The command context.</param>
    [Command("INV", CommandType.RemoteAdmin, Aliases = new[] { "invinfo", "loadout" }, Description = "Inspects or modifies a player's inventory and ammo (list, give, clear, drop, loadout).", Usage = "%player% list/give/clear/drop/loadout [ItemNameOrId]")]
    private void OnInventoryCommand(CommandContext context)
    {
        var ctx = new RaStyleArgs(context);

        if (ctx.Targets.Count == 0)
        {
            ctx.Reply(
                "Usage: INV <PlayerId> [list|give <Item> [Ammo] [Code|S B O]|mag <Ammo>|mods <Code|S B O>|clear|drop|loadout]\nExamples:\n" +
                "  INV 1 list\n" +
                "  INV 1 give e11 40 1 2 1\n" +
                "  INV 1 mag 99\n" +
                "  INV 1 mods 1 2 1\n" +
                "  INV 1 clear\n" +
                "  INV 1 drop\n" +
                "  INV 1 loadout",
                false);
            return;
        }

        string action = string.IsNullOrEmpty(ctx.XValue) ? "list" : ctx.XValue.Trim().ToLowerInvariant();
        string arg = string.IsNullOrEmpty(ctx.Reason) ? string.Empty : ctx.Reason.Trim();

        switch (action)
        {
            case "list":
            case "info":
            {
                StringBuilder sb = new();
                foreach (Player target in ctx.Targets)
                {
                    List<Item> items = target.Items;
                    Item held = target.CurrentItem;
                    sb.AppendLine($"=== {target.Nickname} (ID: {target.Id}) [{items.Count}/8 items] ===");
                    sb.AppendLine($"Held: {(held != null ? $"{held.Type} (#{held.Serial}, dur: {held.Durability:0.#})" : "None")}");
                    sb.AppendLine($"Ammo: 9mm={target.GetAmmo(ItemType.Ammo9x19)}, 5.56mm={target.GetAmmo(ItemType.Ammo556x45)}, 7.62mm={target.GetAmmo(ItemType.Ammo762x39)}");
                    if (items.Count == 0)
                    {
                        sb.AppendLine("Items: (empty)");
                    }
                    else
                    {
                        for (int i = 0; i < items.Count; i++)
                        {
                            Item it = items[i];
                            string extra = it.IsWeapon
                                ? $"Ammo: {it.Ammo}/{it.MaxAmmo}, Mods: {it.AttachmentsCode} ({it.SightAttachment}/{it.BarrelAttachment}/{it.OtherAttachment})"
                                : $"Dur: {it.Durability:0.#}";
                            sb.AppendLine($"  [{i + 1}] {it.Type} (#{it.Serial}) - {extra}{(it.IsHeld ? " [HELD]" : string.Empty)}");
                        }
                    }
                }

                ctx.Reply(sb.ToString().TrimEnd(), true);
                break;
            }

            case "give":
            case "add":
            {
                string[] parts = string.IsNullOrEmpty(arg)
                    ? new string[0]
                    : arg.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                string itemToken = parts.Length > 0 ? parts[0] : string.Empty;

                if (!ItemType.TryParse(itemToken, out ItemType itemType) || itemType == ItemType.None)
                {
                    ctx.Reply($"Unknown or unsupported item '{itemToken}' on this server version. Example items: o5, medkit, e11, crossvec, mp7, logicer, usp, scp500, scp207, adrenaline, coin.", false);
                    return;
                }

                int customAmmo = parts.Length > 1 && int.TryParse(parts[1], out int parsedAmmo) ? parsedAmmo : -1;
                bool hasTripleMods = parts.Length >= 5 &&
                    int.TryParse(parts[2], out _) &&
                    int.TryParse(parts[3], out _) &&
                    int.TryParse(parts[4], out _);
                int sight = hasTripleMods ? int.Parse(parts[2]) : 0;
                int barrel = hasTripleMods ? int.Parse(parts[3]) : 0;
                int other = hasTripleMods ? int.Parse(parts[4]) : 0;
                bool hasCodeMod = !hasTripleMods && parts.Length >= 3 && uint.TryParse(parts[2], out _);
                uint modCode = hasCodeMod ? uint.Parse(parts[2]) : 0U;

                int given = 0;
                foreach (Player target in ctx.Targets)
                {
                    if (itemType.IsAmmo)
                    {
                        target.AddAmmo(itemType, customAmmo > 0 ? customAmmo : 60);
                        given++;
                    }
                    else
                    {
                        Item added;
                        if (hasTripleMods)
                            added = target.AddItem(itemType, customAmmo, sight, barrel, other);
                        else if (hasCodeMod)
                            added = target.AddItem(itemType, customAmmo, modCode);
                        else if (customAmmo >= 0)
                            added = target.AddItem(itemType, customAmmo);
                        else
                            added = target.AddItem(itemType);

                        if (added != null)
                        {
                            if (target.CurrentItemType == ItemType.None)
                                added.Equip();
                            given++;
                        }
                    }
                }

                ctx.Reply($"Gave {itemType} to {given}/{ctx.Targets.Count} player(s).", given > 0);
                break;
            }

            case "mag":
            case "ammo":
            {
                if (!int.TryParse(arg, out int magAmmo) || magAmmo < 0)
                {
                    ctx.Reply("Usage: INV <PlayerId> mag <Ammo>", false);
                    return;
                }

                int updated = 0;
                foreach (Player target in ctx.Targets)
                {
                    Item held = target.CurrentItem;
                    if (held != null)
                    {
                        held.Ammo = magAmmo;
                        updated++;
                    }
                }

                ctx.Reply($"Updated held item magazine ammo to {magAmmo} for {updated}/{ctx.Targets.Count} player(s).", updated > 0);
                break;
            }

            case "mods":
            case "attachments":
            {
                string[] parts = string.IsNullOrEmpty(arg)
                    ? new string[0]
                    : arg.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);

                bool isTriple = parts.Length >= 3 &&
                    int.TryParse(parts[0], out _) &&
                    int.TryParse(parts[1], out _) &&
                    int.TryParse(parts[2], out _);
                bool isCode = !isTriple && parts.Length == 1 && uint.TryParse(parts[0], out _);

                if (!isTriple && !isCode)
                {
                    ctx.Reply("Usage: INV <PlayerId> mods <Code | Sight Barrel Other>\nExamples:\n  INV 1 mods 1 2 1\n  INV 1 mods 68", false);
                    return;
                }

                int updated = 0;
                foreach (Player target in ctx.Targets)
                {
                    Item held = target.CurrentItem;
                    if (held == null || !held.IsWeapon)
                        continue;

                    if (isTriple)
                        held.SetAttachments(int.Parse(parts[0]), int.Parse(parts[1]), int.Parse(parts[2]));
                    else
                        held.SetAttachments(uint.Parse(parts[0]));

                    updated++;
                }

                ctx.Reply($"Updated attachments on held weapon for {updated}/{ctx.Targets.Count} player(s).", updated > 0);
                break;
            }

            case "clear":
            {
                foreach (Player target in ctx.Targets)
                    target.ClearInventory(clearAmmo: true);

                ctx.Reply($"Cleared inventory and ammo for {ctx.Targets.Count} player(s).", true);
                break;
            }

            case "drop":
            {
                foreach (Player target in ctx.Targets)
                    target.DropAllItems();

                ctx.Reply($"Dropped all items and ammo for {ctx.Targets.Count} player(s).", true);
                break;
            }

            case "loadout":
            {
                ItemType[] preset =
                {
                    ItemType.KeycardO5,
                    ItemType.GunE11SR,
                    ItemType.GunCOM18,
                    ItemType.Medkit,
                    ItemType.Adrenaline,
                    ItemType.SCP500,
                    ItemType.GrenadeFrag,
                };

                foreach (Player target in ctx.Targets)
                {
                    target.ResetInventory(preset, clearAmmo: true);
                    target.SetAmmo(ItemType.Ammo556x45, 120);
                    target.SetAmmo(ItemType.Ammo9x19, 60);
                    target.CurrentItemType = ItemType.GunE11SR;
                }

                ctx.Reply($"Applied combat loadout to {ctx.Targets.Count} player(s)!", true);
                break;
            }

            default:
                ctx.Reply($"Unknown subcommand '{action}'. Use: list, give <Item>, mag <Ammo>, mods <Code|S B O>, clear, drop, or loadout.", false);
                break;
        }
    }

    /// <summary>
    /// Custom Remote Admin command demonstrating the universal <see cref="LegacyLab.API.Features.Wrappers.Pickup"/> API across v5–v13.
    /// <para>
    /// Usage: PICKUP &lt;PlayerId&gt; [count|spawn &lt;Item&gt;|clear [Item]]
    /// </para>
    /// </summary>
    /// <param name="context">The command context.</param>
    [Command("PICKUP", CommandType.RemoteAdmin, Aliases = new[] { "pk", "pickups" }, Description = "Spawns, counts, or clears item pickups on the map.", Usage = "%player% count/spawn/clear [ItemNameOrId]")]
    private void OnPickupCommand(CommandContext context)
    {
        var ctx = new RaStyleArgs(context);

        const string pickupUsage =
            "Usage: PICKUP <PlayerId> [count|spawn <Item> [Scale|X Y Z]|scale <Scale|X Y Z>|clear [Item]]\nExamples:\n" +
            "  PICKUP count\n" +
            "  PICKUP 1 spawn o5\n" +
            "  PICKUP 1 spawn o5 3\n" +
            "  PICKUP 1 spawn o5 2 0.5 2\n" +
            "  PICKUP scale 2.5\n" +
            "  PICKUP clear o5\n" +
            "  PICKUP clear";

        if (string.IsNullOrEmpty(ctx.XValue))
        {
            ctx.Reply(pickupUsage, false);
            return;
        }

        string action = ctx.XValue.Trim().ToLowerInvariant();
        string arg = string.IsNullOrEmpty(ctx.Reason) ? string.Empty : ctx.Reason.Trim();

        switch (action)
        {
            case "count":
            case "list":
            {
                List<LegacyLab.API.Features.Wrappers.Pickup> all = LegacyLab.API.Features.Wrappers.Pickup.List;
                ctx.Reply($"There are currently {all.Count} pickup(s) on the map.", true);
                break;
            }

            case "spawn":
            {
                if (ctx.Targets.Count == 0 || string.IsNullOrEmpty(arg))
                {
                    ctx.Reply("Usage: PICKUP <PlayerId> spawn <ItemNameOrId> [Scale | ScaleX ScaleY ScaleZ]\nExample: PICKUP 1 spawn o5 3", false);
                    return;
                }

                string[] parts = arg.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                string itemInput = parts[0];

                if (!LegacyLab.API.Enums.ItemType.TryParse(itemInput, out LegacyLab.API.Enums.ItemType itemType) || itemType == LegacyLab.API.Enums.ItemType.None)
                {
                    ctx.Reply($"Unknown or unsupported item '{itemInput}' on this server version.", false);
                    return;
                }

                bool hasCustomScale = TryParseScale(parts, 1, out float sx, out float sy, out float sz);

                int spawnedCount = 0;
                foreach (Player target in ctx.Targets)
                {
                    LegacyLab.API.Features.Wrappers.Pickup spawned = hasCustomScale
                        ? target.SpawnPickup(itemType, sx, sy, sz)
                        : target.SpawnPickup(itemType);
                    if (spawned != null)
                        spawnedCount++;
                }

                string scaleInfo = hasCustomScale ? $" (scale: {sx}x{sy}x{sz})" : string.Empty;
                ctx.Reply($"Spawned {spawnedCount} '{itemType}' pickup(s){scaleInfo} at target player position(s)!", spawnedCount > 0);
                break;
            }

            case "scale":
            case "size":
            {
                if (string.IsNullOrEmpty(arg))
                {
                    ctx.Reply("Usage: PICKUP scale <UniformScale | ScaleX ScaleY ScaleZ>\nExample: PICKUP scale 2.5", false);
                    return;
                }

                string[] parts = arg.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                if (!TryParseScale(parts, 0, out float sx, out float sy, out float sz))
                {
                    ctx.Reply("Invalid scale format. Usage: PICKUP scale <UniformScale | ScaleX ScaleY ScaleZ>", false);
                    return;
                }

                List<LegacyLab.API.Features.Wrappers.Pickup> all = LegacyLab.API.Features.Wrappers.Pickup.List;
                for (int i = 0; i < all.Count; i++)
                {
                    all[i].SetScale(sx, sy, sz);
                }

                ctx.Reply($"Scaled {all.Count} pickup(s) on the map to ({sx}, {sy}, {sz})!", true);
                break;
            }

            case "clear":
            {
                if (!string.IsNullOrEmpty(arg))
                {
                    if (!LegacyLab.API.Enums.ItemType.TryParse(arg, out LegacyLab.API.Enums.ItemType filterType) || filterType == LegacyLab.API.Enums.ItemType.None)
                    {
                        ctx.Reply($"Unknown item '{arg}' to clear.", false);
                        return;
                    }

                    int clearedFiltered = LegacyLab.API.Features.Wrappers.Pickup.ClearAll(filterType);
                    ctx.Reply($"Cleared {clearedFiltered} '{filterType}' pickup(s) from the map.", true);
                }
                else
                {
                    int clearedAll = LegacyLab.API.Features.Wrappers.Pickup.ClearAll();
                    ctx.Reply($"Cleared all {clearedAll} pickup(s) from the map.", true);
                }

                break;
            }

            default:
                ctx.Reply(pickupUsage, false);
                break;
        }
    }
}
