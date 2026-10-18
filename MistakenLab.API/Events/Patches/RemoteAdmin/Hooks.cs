using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using UnityEngine;

using MistakenLab.API.Events;
using MistakenLab.API.Events.EventArgs.Player;

using RemoteAdmin;

using PlayerWrapper = MistakenLab.API.Features.Wrappers.Player;

namespace MistakenLab.API.Events.Patches.RemoteAdmin;

public sealed class RaContext
{
    private readonly Dictionary<PlayerWrapper, string> _denied = new();

    public PlayerWrapper Sender { get; }
    public global::RemoteAdmin.QueryProcessor RawSender { get; }
    public string Program { get; }
    public string XValue { get; }
    public List<PlayerWrapper> Targets { get; }

    internal Dictionary<PlayerWrapper, string> Denied => _denied;

    internal RaContext(global::RemoteAdmin.QueryProcessor sender, string program, string x, List<PlayerWrapper> targets)
    {
        RawSender = sender;
        Sender = sender != null ? PlayerWrapper.Get(sender.gameObject) : null;
        Program = program;
        XValue = x;
        Targets = targets;
    }

    public bool TryGetInt(out int value) => int.TryParse(XValue, out value);

    public void Deny(PlayerWrapper target, string response = null)
    {
        _denied[target] = response ?? "Action cancelled by plugin.";
        Targets.Remove(target);
    }
}

public static class Hooks
{
    private static readonly Dictionary<string, Action<RaContext>> Handlers = new(StringComparer.OrdinalIgnoreCase);

    static Hooks()
    {
        Register("BAN", ctx =>
        {
            if (!ctx.TryGetInt(out int duration))
                return;

            foreach (var target in ctx.Targets.ToList())
            {
                var ev = new PlayerBanningEventArgs(target, duration, string.Empty);
                PlayerEvents.OnPlayerBanning(ev);

                if (!ev.IsAllowed)
                {
                    ctx.Deny(target, ev.Response);
                }
            }
        });
    }

    [ThreadStatic] public static string ActiveProgram;

    public static bool IsActive(string program)
        => string.Equals(ActiveProgram, program, StringComparison.OrdinalIgnoreCase);

    public static void Register(string program, Action<RaContext> handler) => Handlers[program] = handler;

    internal static bool TryGetHandler(string program, out Action<RaContext> handler)
    {
        handler = null;
        return program != null && Handlers.TryGetValue(program, out handler);
    }

    internal static List<PlayerWrapper> Resolve(string playerIds)
    {
        var result = new List<PlayerWrapper>();
        foreach (string s in playerIds.Split('.'))
        {
            if (!int.TryParse(s, out int id))
                continue;

#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 || SERVER_IS_8
            foreach (GameObject go in PlayerManager.singleton.players)
#elif SERVER_IS_9 || SERVER_IS_10
            foreach (GameObject go in PlayerManager.players)
#endif
            {
                PlayerWrapper ply = PlayerWrapper.Get(go);
                if (ply != null && ply.Id == id)
                {
                    result.Add(ply);
                    break;
                }
            }
        }
        return result;
    }
}

#if SERVER_IS_8
[HarmonyPatch(typeof(global::RemoteAdmin.QueryProcessor), nameof(global::RemoteAdmin.QueryProcessor.StandardizedQueryModel1))]
public static class RemoteAdminQueryPatch
{
    public static bool Prefix(
        global::RemoteAdmin.QueryProcessor __instance,
        string programName,
        ref string playerIds,
        string xValue,
        ref bool replySent)
    {
        if (!Hooks.TryGetHandler(programName, out var handler) || string.IsNullOrEmpty(playerIds))
            return true;

        var targets = Hooks.Resolve(playerIds);
        if (targets.Count == 0)
            return true; // Error z gierki (np. missing argumenty)

        var ctx = new RaContext(__instance, programName, xValue, new List<PlayerWrapper>(targets));
        handler(ctx);

        if (ctx.Denied.Count == 0)
        {
            Hooks.ActiveProgram = programName;
            return true;
        }

        if (ctx.Targets.Count == 0)
        {
            __instance.TargetReply(__instance.connectionToClient,
                $"{programName}#{ctx.Denied.Values.First()}", false, true, string.Empty);
            replySent = true;
            return false;
        }

        playerIds = string.Join(".", ctx.Targets.Select(p => p.Id));
        Hooks.ActiveProgram = programName;
        return true;
    }

    public static void Finalizer() => Hooks.ActiveProgram = null;
}
#endif

#if SERVER_IS_9 || SERVER_IS_10
[HarmonyPatch(typeof(global::RemoteAdmin.CommandProcessor), nameof(global::RemoteAdmin.CommandProcessor.StandardizedQueryModel1))]
public static class RemoteAdminQueryPatch
{
    public static bool Prefix(
        CommandSender sender,
        string programName,
        ref string playerIds,
        string xValue,
        ref bool replySent)
    {
        if (!Hooks.TryGetHandler(programName, out var handler) || string.IsNullOrEmpty(playerIds))
            return true;

        var targets = Hooks.Resolve(playerIds);
        if (targets.Count == 0)
            return true; // Error z gierki (np. missing argumenty)

        QueryProcessor processor = sender is PlayerCommandSender ? (sender as PlayerCommandSender).Processor : (QueryProcessor)null;
        var ctx = new RaContext(processor, programName, xValue, new List<PlayerWrapper>(targets));
        handler(ctx);

        if (ctx.Denied.Count == 0)
        {
            Hooks.ActiveProgram = programName;
            return true;
        }

        if (ctx.Targets.Count == 0)
        {
            processor.TargetReply(processor.connectionToClient,
                $"{programName}#{ctx.Denied.Values.First()}", false, true, string.Empty);
            replySent = true;
            return false;
        }

        playerIds = string.Join(".", ctx.Targets.Select(p => p.Id));
        Hooks.ActiveProgram = programName;
        return true;
    }

    public static void Finalizer() => Hooks.ActiveProgram = null;
}
#endif
