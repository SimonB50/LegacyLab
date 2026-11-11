using System;
using System.Collections.Generic;
using System.Text;

using LegacyLab.API.Features.Commands;
using LegacyLab.API.Features.Wrappers;

using Generator = LegacyLab.API.Features.Wrappers.Generator;
using Locker = LegacyLab.API.Features.Wrappers.Locker;
using Ragdoll = LegacyLab.API.Features.Wrappers.Ragdoll;

namespace LegacyLab.ExamplePlugin;

public partial class ExamplePlugin
{
    private const float NearDistance = 5f;

    [Command("RAGDOLLS", CommandType.RemoteAdmin, Aliases = new[] { "rags" }, Description = "Tests the Ragdoll wrapper.", Usage = "list | near | destroy (nearest) | mine | clear")]
    private void OnRagdollsCommand(CommandContext ctx)
    {
        string action = ctx.GetArgument(0, "list").ToLowerInvariant();
        List<Ragdoll> all = Ragdoll.List;
        switch (action)
        {
            case "near":
            case "destroy":
            {
                Ragdoll nearest = Nearest(ctx, all, r => r.PositionX, r => r.PositionY, r => r.PositionZ);
                if (nearest == null)
                {
                    ctx.Reply($"[RAGDOLLS] No body within {NearDistance} m of you.", false);
                    return;
                }

                string info = Describe(nearest);
                if (action == "destroy")
                    nearest.Destroy();

                ctx.Reply($"[RAGDOLLS] {(action == "destroy" ? "Destroyed" : "Nearest")}: {info}", true);
                break;
            }

            case "mine":
            {
                List<Ragdoll> mine = Ragdoll.GetBy(ctx.Sender);
                ctx.Reply($"[RAGDOLLS] You have {mine.Count} body/bodies:\n" + Join(mine, Describe), true);
                break;
            }

            case "clear":
                foreach (Ragdoll ragdoll in all)
                    ragdoll.Destroy();

                ctx.Reply($"[RAGDOLLS] Destroyed {all.Count} body/bodies.", true);
                break;

            default:
                ctx.Reply($"[RAGDOLLS] {all.Count} body/bodies:\n" + Join(all, Describe), true);
                break;
        }
    }

    [Command("LOCKERS", CommandType.RemoteAdmin, Aliases = new[] { "lck" }, Description = "Tests the Locker wrapper (on the locker nearest to you).", Usage = "list | near | open [chamber|all] | close [chamber|all]")]
    private void OnLockersCommand(CommandContext ctx)
    {
        string action = ctx.GetArgument(0, "list").ToLowerInvariant();
        List<Locker> all = Locker.List;
        if (action == "list")
        {
            ctx.Reply($"[LOCKERS] {all.Count} locker(s):\n" + Join(all, Describe), true);
            return;
        }

        Locker locker = Nearest(ctx, all, l => l.PositionX, l => l.PositionY, l => l.PositionZ);
        if (locker == null)
        {
            ctx.Reply($"[LOCKERS] No locker within {NearDistance} m of you.", false);
            return;
        }

        switch (action)
        {
            case "open":
            case "close":
            {
                bool open = action == "open";
                string which = ctx.GetArgument(1, "all").ToLowerInvariant();
                bool ok;
                if (which == "all")
                {
                    locker.IsOpen = open;
                    ok = true;
                }
                else if (int.TryParse(which, out int chamber))
                {
                    ok = locker.SetChamberOpen(chamber, open);
                }
                else
                {
                    ctx.Reply("Usage: LOCKERS open|close [chamber|all]", false);
                    return;
                }

                ctx.Reply(ok ? $"[LOCKERS] {(open ? "Opened" : "Closed")} chamber(s) {which}: {Describe(locker)}" : $"[LOCKERS] Chamber {which} does not exist or cannot be opened ({locker.ChamberCount} chamber(s)).", ok);
                break;
            }

            default:
                ctx.Reply($"[LOCKERS] Nearest: {Describe(locker)}", true);
                break;
        }
    }

    [Command("GENERATORS", CommandType.RemoteAdmin, Aliases = new[] { "gens" }, Description = "Tests the Generator wrapper (v8+).", Usage = "list | open/close/unlock/lock/activate/stop/engage [near|all|<index>] | time <seconds> [near|all|<index>]")]
    private void OnGeneratorsCommand(CommandContext ctx)
    {
        if (!Generator.IsSupported)
        {
            ctx.Reply("[GENERATORS] Generators do not exist on this game version (v8+).", false);
            return;
        }

        string action = ctx.GetArgument(0, "list").ToLowerInvariant();
        List<Generator> all = Generator.List;
        if (action == "list")
        {
            ctx.Reply($"[GENERATORS] {all.Count} generator(s), {Generator.EngagedCount} engaged:\n" + Join(all, Describe), true);
            return;
        }

        float seconds = 0f;
        int targetArg = 1;
        if (action == "time")
        {
            if (!TryParseFloat(ctx.GetArgument(1), out seconds))
            {
                ctx.Reply("Usage: GENERATORS time <seconds> [near|all|<index>]", false);
                return;
            }

            targetArg = 2;
        }

        string target = ctx.GetArgument(targetArg, "near").ToLowerInvariant();
        List<Generator> targets = new();
        if (target == "all")
        {
            targets.AddRange(all);
        }
        else if (int.TryParse(target, out int index) && index >= 0 && index < all.Count)
        {
            targets.Add(all[index]);
        }
        else
        {
            Generator nearest = Nearest(ctx, all, g => g.PositionX, g => g.PositionY, g => g.PositionZ);
            if (nearest != null)
                targets.Add(nearest);
        }

        if (targets.Count == 0)
        {
            ctx.Reply($"[GENERATORS] No generator found ({target}; nearest must be within {NearDistance} m).", false);
            return;
        }

        foreach (Generator generator in targets)
        {
            switch (action)
            {
                case "open":
                    generator.IsOpen = true;
                    break;

                case "close":
                    generator.IsOpen = false;
                    break;

                case "unlock":
                    generator.IsUnlocked = true;
                    break;

                case "lock":
                    generator.IsUnlocked = false;
                    break;

                case "activate":
                    generator.IsActivating = true;
                    break;

                case "stop":
                    generator.IsActivating = false;
                    break;

                case "engage":
                    generator.Engage();
                    break;

                case "time":
                    generator.TimeLeft = seconds;
                    break;

                default:
                    ctx.Reply("Usage: GENERATORS list | open/close/unlock/lock/activate/stop/engage [near|all|<index>] | time <seconds> [near|all|<index>]", false);
                    return;
            }
        }

        ctx.Reply($"[GENERATORS] {action} applied to {targets.Count} generator(s):\n" + Join(targets, Describe), true);
    }

    private static string Describe(Ragdoll ragdoll) =>
        $"'{ragdoll.Nickname}' (owner online: {ragdoll.Owner?.Nickname ?? "no"}), role {ragdoll.Role}, killed by {ragdoll.DamageType}, room {ragdoll.Room?.Name ?? "?"} ({ragdoll.PositionX:0.0}, {ragdoll.PositionY:0.0}, {ragdoll.PositionZ:0.0})";

    private static string Describe(Locker locker)
    {
        StringBuilder chambers = new();
        for (int i = 0; i < locker.ChamberCount; i++)
            chambers.Append(locker.IsChamberOpen(i) ? 'O' : '-');

        return $"room {locker.Room?.Name ?? "?"}, chambers [{chambers}] (O = open), ({locker.PositionX:0.0}, {locker.PositionY:0.0}, {locker.PositionZ:0.0})";
    }

    private static string Describe(Generator generator) =>
        $"room {generator.Room?.Name ?? "?"}: open={generator.IsOpen}, unlocked={generator.IsUnlocked}, activating={generator.IsActivating}, engaged={generator.IsEngaged}, time left {generator.TimeLeft:0.0}/{generator.ActivationTime:0} s";

    private static string Join<T>(List<T> items, Func<T, string> describe)
    {
        StringBuilder sb = new();
        for (int i = 0; i < items.Count && i < 30; i++)
            sb.Append('#').Append(i).Append(' ').Append(describe(items[i])).Append('\n');

        if (items.Count > 30)
            sb.Append("... and ").Append(items.Count - 30).Append(" more");

        return sb.ToString().TrimEnd();
    }

    private static T Nearest<T>(CommandContext ctx, List<T> items, Func<T, float> x, Func<T, float> y, Func<T, float> z)
        where T : class
    {
        Player sender = ctx.Sender;
        if (sender == null)
            return null;

        T best = null;
        float bestDistance = NearDistance * NearDistance;
        foreach (T item in items)
        {
            float dx = x(item) - sender.PositionX;
            float dy = y(item) - sender.PositionY;
            float dz = z(item) - sender.PositionZ;
            float distance = (dx * dx) + (dy * dy) + (dz * dz);
            if (distance <= bestDistance)
            {
                best = item;
                bestDistance = distance;
            }
        }

        return best;
    }
}
