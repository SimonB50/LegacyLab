using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

using HarmonyLib;

using LegacyLab.API.Events.EventArgs.Player;
using LegacyLab.API.Events.EventArgs.Server;
using LegacyLab.API.Features.Commands;

using RemoteAdmin;

using UnityEngine;

using PlayerWrapper = LegacyLab.API.Features.Wrappers.Player;

namespace LegacyLab.API.Events.Patches.RemoteAdmin;

public sealed class RaContext
{
    private readonly Dictionary<PlayerWrapper, string> _denied = new();

    public PlayerWrapper Sender { get; }
    public global::RemoteAdmin.QueryProcessor RawSender { get; }
    public string Program { get; }
    public string XValue { get; }
    public List<PlayerWrapper> Targets { get; }
    public string Reason { get; }
    public string[] Arguments { get; }
    public bool IsDenied { get; private set; }
    public string DenialReason { get; private set; }
    public bool IsHandled { get; private set; }
    public string ReplyMessage { get; private set; }
    public bool ReplySuccess { get; private set; }

    internal Dictionary<PlayerWrapper, string> Denied => this._denied;

    internal RaContext(
        global::RemoteAdmin.QueryProcessor sender,
        string program,
        string x,
        List<PlayerWrapper> targets,
        string reason = "",
        string[] arguments = null)
    {
        this.RawSender = sender;
        this.Sender = sender != null ? PlayerWrapper.Get(sender.gameObject) : null;
        this.Program = program;
        this.XValue = x;
        this.Targets = targets;
        this.Reason = reason ?? string.Empty;
        this.Arguments = arguments ?? new string[0];
    }

    public bool TryGetInt(out int value)
    {
#if SERVER_IS_10
        try
        {
            value = Misc.RelativeTimeToSeconds(this.XValue, 60);
            if (value < 0)
            {
                value = 0;
            }

            return true;
        }
        catch
        {
            return int.TryParse(this.XValue, out value);
        }
#elif SERVER_GE_11
        try
        {
            long seconds = Misc.RelativeTimeToSeconds(this.XValue, 60);
            if (seconds < 0)
            {
                seconds = 0;
            }

            value = (int)seconds;
            return true;
        }
        catch
        {
            return int.TryParse(this.XValue, out value);
        }
#else
        return int.TryParse(this.XValue, out value);
#endif
    }

    public void Deny(string response = null)
    {
        this.IsDenied = true;
        this.DenialReason = response ?? "Action cancelled by plugin.";
    }

    public void Deny(PlayerWrapper target, string response = null)
    {
        this._denied[target] = response ?? "Action cancelled by plugin.";
        this.Targets.Remove(target);
    }

    public void Reply(string message, bool success = true)
    {
        this.IsHandled = true;
        this.ReplyMessage = message;
        this.ReplySuccess = success;
    }
}

public static class Hooks
{
    private static readonly Dictionary<string, Action<RaContext>> Handlers = new(StringComparer.OrdinalIgnoreCase);
#if SERVER_GE_11
    private static readonly Dictionary<string, CustomRaCommand> CustomCommands = new(StringComparer.OrdinalIgnoreCase);
#endif

    static Hooks()
    {
        Register("BAN", ctx =>
        {
            if (!ctx.TryGetInt(out int duration))
            {
                return;
            }

            foreach (var target in ctx.Targets.ToList())
            {
                if (duration <= 0)
                {
                    var kick = new PlayerKickingEventArgs(target, ctx.Reason, ctx.Sender, ctx.Sender?.LogName);
                    PlayerEvents.OnPlayerKicking(kick);

                    if (!kick.IsAllowed)
                    {
                        ctx.Deny(target, "Action cancelled by plugin.");
                    }

                    continue;
                }

                var ev = new PlayerBanningEventArgs(target, duration, ctx.Reason, ctx.Sender, ctx.Sender?.LogName);
                PlayerEvents.OnPlayerBanning(ev);

                if (!ev.IsAllowed)
                {
                    ctx.Deny(target, ev.Response);
                }
            }
        });

#if SERVER_GE_7
        Register("MUTE", ctx =>
        {
            foreach (var target in ctx.Targets.ToList())
            {
                var ev = new PlayerMutingEventArgs(target, ctx.Sender, isIntercom: false);
                PlayerEvents.OnPlayerMuting(ev);

                if (!ev.IsAllowed)
                {
                    ctx.Deny(target, ev.Response);
                }
            }

            if (ctx.Targets.Count > 0)
            {
                Patches.Player.MutePatch.CurrentIssuer = ctx.Sender;
            }
        });

        Register("UNMUTE", ctx =>
        {
            foreach (var target in ctx.Targets.ToList())
            {
                var ev = new PlayerUnmutingEventArgs(target, ctx.Sender, isIntercom: false);
                PlayerEvents.OnPlayerUnmuting(ev);

                if (!ev.IsAllowed)
                {
                    ctx.Deny(target, ev.Response);
                }
            }

            if (ctx.Targets.Count > 0)
            {
                Patches.Player.MutePatch.CurrentIssuer = ctx.Sender;
            }
        });

        Register(
            "IMUTE",
            ctx =>
            {
                foreach (var target in ctx.Targets.ToList())
                {
                    var ev = new PlayerMutingEventArgs(target, ctx.Sender, isIntercom: true);
                    PlayerEvents.OnPlayerMuting(ev);

                    if (!ev.IsAllowed)
                    {
                        ctx.Deny(target, ev.Response);
                    }
                }

                if (ctx.Targets.Count > 0)
                {
                    Patches.Player.MutePatch.CurrentIssuer = ctx.Sender;
                }
            },
            aliases: new[] { "intercommute" });

        Register(
            "IUNMUTE",
            ctx =>
            {
                foreach (var target in ctx.Targets.ToList())
                {
                    var ev = new PlayerUnmutingEventArgs(target, ctx.Sender, isIntercom: true);
                    PlayerEvents.OnPlayerUnmuting(ev);

                    if (!ev.IsAllowed)
                    {
                        ctx.Deny(target, ev.Response);
                    }
                }

                if (ctx.Targets.Count > 0)
                {
                    Patches.Player.MutePatch.CurrentIssuer = ctx.Sender;
                }
            },
            aliases: new[] { "intercomunmute" });
#endif
    }

    [ThreadStatic]
    private static string _activeProgram;

    public static string ActiveProgram
    {
        get => _activeProgram;
        set => _activeProgram = value;
    }

    public static bool IsActive(string program)
        => string.Equals(ActiveProgram, program, StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// Registers a Remote Admin command, or a hook running before a built-in command with the same name.
    /// </summary>
    /// <param name="program">The command name.</param>
    /// <param name="handler">The handler. Call <see cref="RaContext.Reply"/> to handle the command.</param>
    /// <param name="description">The description shown in Remote Admin (v11+).</param>
    /// <param name="usage">The usage arguments shown in Remote Admin (v11+).</param>
    /// <param name="aliases">Alternative command names.</param>
    /// <param name="permission">A LegacyLab permission (see <see cref="Features.Permissions"/>) the sender must have;
    /// senders without it are refused before <paramref name="handler"/> runs.</param>
    public static void Register(
        string program,
        Action<RaContext> handler,
        string description = null,
        string[] usage = null,
        string[] aliases = null,
        string permission = null)
    {
        if (string.IsNullOrEmpty(program) || handler == null)
        {
            return;
        }

        if (!string.IsNullOrEmpty(permission))
        {
            Action<RaContext> inner = handler;
            handler = ctx =>
            {
                if (Features.Permissions.Has(ctx.Sender, permission))
                    inner(ctx);
                else
                    ctx.Reply($"You don't have permission to use {program} ({permission}).", false);
            };
        }

        Handlers[program] = handler;
        if (aliases != null)
        {
            foreach (string alias in aliases)
            {
                if (!string.IsNullOrEmpty(alias))
                {
                    Handlers[alias] = handler;
                }
            }
        }

#if SERVER_GE_11
        RegisterCommandMetadata(program, description, usage, aliases);
#endif
    }

    /// <summary>
    /// Removes a command or hook registered with <see cref="Register"/>, together with the aliases that point to the
    /// same handler. A built-in command it was hooked onto works as before.
    /// </summary>
    /// <param name="program">The command name.</param>
    /// <returns><see langword="true"/> if it was registered.</returns>
    public static bool Unregister(string program)
    {
        if (string.IsNullOrEmpty(program) || !Handlers.TryGetValue(program, out Action<RaContext> handler))
            return false;

        foreach (string name in Handlers.Where(entry => entry.Value == handler).Select(entry => entry.Key).ToList())
            Handlers.Remove(name);

#if SERVER_GE_11
        UnregisterCommandMetadata(program);
#endif
        return true;
    }

#if SERVER_GE_11
    /// <summary>
    /// Removes a command registered with <see cref="RegisterCommandMetadata"/> from the Remote Admin command list,
    /// restoring the vanilla command it wrapped (if any).
    /// </summary>
    /// <param name="program">The command name.</param>
    internal static void UnregisterCommandMetadata(string program)
    {
        if (program == null || !CustomCommands.TryGetValue(program, out var existing))
            return;

        CustomCommands.Remove(program);
        var cmdHandler = CommandProcessor.RemoteAdminCommandHandler;
        if (cmdHandler == null)
            return;

        cmdHandler.UnregisterCommand(existing);
        if (existing.InnerCommand != null)
            cmdHandler.RegisterCommand(existing.InnerCommand);

        RefreshSyncedCommandCache();
    }

    internal static void RegisterCommandMetadata(
        string program,
        string description,
        string[] usage,
        string[] aliases)
    {
        var cmdHandler = CommandProcessor.RemoteAdminCommandHandler;
        if (cmdHandler == null)
        {
            return;
        }

        if (CustomCommands.TryGetValue(program, out var existingCustom))
        {
            cmdHandler.UnregisterCommand(existingCustom);
            if (existingCustom.InnerCommand != null)
            {
                cmdHandler.RegisterCommand(existingCustom.InnerCommand);
            }

            CustomCommands.Remove(program);
        }

        CustomRaCommand customCmd;
        if (cmdHandler.TryGetCommand(program, out var vanillaCmd))
        {
            // If no metadata override was provided for a built-in command, keep the vanilla command as-is
            if (description == null && usage == null && aliases == null)
            {
                return;
            }

            string[] effectiveAliases = aliases ?? vanillaCmd.Aliases;
            if (effectiveAliases != null && Handlers.TryGetValue(program, out var handler))
            {
                foreach (string alias in effectiveAliases)
                {
                    if (!string.IsNullOrEmpty(alias))
                    {
                        Handlers[alias] = handler;
                    }
                }
            }

            cmdHandler.UnregisterCommand(vanillaCmd);
            customCmd = new CustomRaCommand(
                vanillaCmd.Command,
                description ?? vanillaCmd.Description,
                usage ?? (vanillaCmd as CommandSystem.IUsageProvider)?.Usage,
                effectiveAliases,
                vanillaCmd);
        }
        else
        {
            customCmd = new CustomRaCommand(
                program.ToLowerInvariant(),
                description ?? "Custom plugin command.",
                usage,
                aliases,
                null);
        }

        CustomCommands[program] = customCmd;
        cmdHandler.RegisterCommand(customCmd);
        RefreshSyncedCommandCache();
    }

    internal static void ReRegisterAllCustomCommands(CommandSystem.ICommandHandler cmdHandler)
    {
        if (cmdHandler == null)
        {
            return;
        }

        foreach (var customCmd in CustomCommands.Values)
        {
            if (customCmd.InnerCommand != null && cmdHandler.TryGetCommand(customCmd.Command, out var currentVanilla))
            {
                cmdHandler.UnregisterCommand(currentVanilla);
            }

            if (!cmdHandler.TryGetCommand(customCmd.Command, out _))
            {
                cmdHandler.RegisterCommand(customCmd);
            }
        }

        RefreshSyncedCommandCache();
    }

    internal static void RefreshSyncedCommandCache()
    {
        if (Mirror.NetworkServer.active)
        {
            QueryProcessor._commands = QueryProcessor.ParseCommandsToStruct(CommandProcessor.GetAllCommands());
        }
    }
#endif

    /// <summary>
    /// Raises <see cref="ServerEvents.RemoteAdminCommandExecuting"/> for a split query.
    /// </summary>
    /// <returns><see langword="null"/> when the query may run, otherwise the event (blocked by a plugin) whose reply must be sent.</returns>
    internal static RemoteAdminCommandExecutingEventArgs RaiseExecuting(PlayerWrapper sender, string rawQuery, string[] query)
    {
        if (query.Length == 0)
            return null;

        // The panel polls REQUEST_DATA ... SILENT every few seconds; reporting it would only spam plugins.
        if (string.Equals(query[0], "REQUEST_DATA", StringComparison.OrdinalIgnoreCase) && IsSilent(query))
            return null;

        var ev = new RemoteAdminCommandExecutingEventArgs(sender, rawQuery, query[0].ToUpperInvariant(), CommandLine.Tail(query));
        ServerEvents.OnRemoteAdminCommandExecuting(ev);
        return ev.IsAllowed ? null : ev;
    }

#if SERVER_GE_9
    internal static PlayerWrapper GetPlayer(CommandSender sender)
    {
        if (sender is not PlayerCommandSender playerSender)
            return null;

#if SERVER_LE_11
        return playerSender.Processor != null ? PlayerWrapper.Get(playerSender.Processor.gameObject) : null;
#else
        return playerSender.ReferenceHub != null ? PlayerWrapper.Get(playerSender.ReferenceHub.gameObject) : null;
#endif
    }
#endif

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
            {
                continue;
            }

#if SERVER_LE_8
            foreach (GameObject go in PlayerManager.singleton.players)
#elif SERVER_GE_9 && SERVER_LE_11
            foreach (GameObject go in PlayerManager.players)
#elif SERVER_GE_12
            foreach (GameObject go in ReferenceHub.AllHubs.Select(h => h.gameObject))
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

#if SERVER_GE_11
    internal static List<PlayerWrapper> Resolve(ArraySegment<string> args, out string[] newargs)
    {
        var hubs = Utils.RAUtils.ProcessPlayerIdOrNamesList(args, 0, out newargs, false);
        if (hubs == null || hubs.Count == 0)
        {
            return new List<PlayerWrapper>();
        }

        return hubs.Select(h => PlayerWrapper.Get(h.gameObject)).Where(p => p != null).ToList();
    }
#endif

    /// <summary>
    /// Gets a value indicating whether a Remote Admin query asks not to be logged in the panel's console
    /// (the panel polls REQUEST_DATA with SILENT every few seconds).
    /// </summary>
    internal static bool IsSilent(string[] query)
    {
        foreach (string part in query)
        {
            if (string.Equals(part, "SILENT", StringComparison.OrdinalIgnoreCase))
                return true;
        }

        return false;
    }

#if SERVER_LE_8
    /// <summary>
    /// Sends the RA player list like the game does (same line format, role colors, overwatch and staff markers), but
    /// with the nicknames the sender is allowed to see.
    /// </summary>
    internal static void SendLegacyPlayerList(global::RemoteAdmin.QueryProcessor qp, string[] query, string q)
    {
        if (qp == null)
            return;

#if SERVER_GE_6
        bool staff = q.ToUpper().Contains("STAFF");
#endif
#if SERVER_IS_8
        // The client colors players by role only when it has this flag; the game sets it on every list request.
        qp.GameplayData = qp.CheckPermissions(query[0].ToUpper(), PlayerPermissions.GameplayData, string.Empty, false);
#elif SERVER_IS_7
        qp.NetworkGameplayData = qp.CheckPermissions(query[0].ToUpper(), PlayerPermissions.GameplayData, string.Empty, false);
#elif SERVER_IS_6
        qp.NetworkGameplayData = qp.CheckPermissions(query[0].ToUpper(), PlayerPermissions.GameplayData, false);
#endif

        PlayerWrapper senderPlayer = PlayerWrapper.Get(qp.gameObject);
        StringBuilder list = new("\n");
        foreach (PlayerWrapper p in PlayerWrapper.List)
        {
            if (p == null || p.GameObject == null)
                continue;

            string nick = p.GetRemoteAdminNickname(senderPlayer) ?? string.Empty;
#if SERVER_GE_6
            if (staff)
            {
                list.Append(p.Id).Append(';').Append(nick).Append('\n');
                continue;
            }
#endif

#if SERVER_GE_7
            ServerRoles roles = p.ServerRoles;
            if (roles != null)
                list.Append(roles.RaEverywhere ? "[~] " : roles.Staff ? "[@] " : roles.RemoteAdmin ? "[RA] " : string.Empty);
#endif
            list.Append('(').Append(p.Id).Append(") ");
#if SERVER_GE_6
            list.Append(nick.Replace("\n", string.Empty).Replace("<", string.Empty).Replace(">", string.Empty));
            if (p.ServerRoles != null && p.ServerRoles.OverwatchEnabled)
                list.Append("<OVRM>");
#else
            list.Append(nick);
#endif
            list.Append('\n');
        }

        string text = list.ToString();
#if SERVER_IS_8
        if (staff)
        {
            ReplyLegacy(qp, "StaffPlayerListReply#" + text, true, !IsSilent(query));
            return;
        }
#elif SERVER_GE_6
        if (staff)
        {
            qp.CallTargetStaffPlayerListResponse(qp.connectionToClient, text);
            return;
        }
#endif

        ReplyLegacy(qp, "REQUEST_DATA:PLAYER_LIST#" + text, true, !IsSilent(query));
    }

    internal static void ReplyLegacy(global::RemoteAdmin.QueryProcessor qp, string message, bool success, bool logToConsole = true)
    {
        if (qp == null)
        {
            return;
        }

#if SERVER_LE_6
        qp.CallTargetReply(qp.connectionToClient, message, success, logToConsole);
#elif SERVER_IS_7
        qp.CallTargetReply(qp.connectionToClient, message, success, logToConsole, string.Empty);
#elif SERVER_IS_8
        qp.TargetReply(qp.connectionToClient, message, success, logToConsole, string.Empty);
#endif
    }
#endif
}

#if SERVER_LE_8
[HarmonyPatch(typeof(global::RemoteAdmin.QueryProcessor), nameof(global::RemoteAdmin.QueryProcessor.ProcessQuery))]
public static class RemoteAdminProcessQueryLegacyPatch
{
    public static bool Prefix(global::RemoteAdmin.QueryProcessor __instance, ref string q)
    {
        if (string.IsNullOrEmpty(q))
        {
            return true;
        }

        string[] query = q.Trim().Split(new char[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
        if (query.Length == 0)
        {
            return true;
        }

        string command = query[0].ToUpper();

        // Server.ExecuteRemoteAdminCommand runs through the host's processor: the sender is the server (null), as on v9+.
        PlayerWrapper raSender = __instance != null && __instance != Server.CommandOutputCapture.HostProcessor
            ? PlayerWrapper.Get(__instance.gameObject)
            : null;
        RemoteAdminCommandExecutingEventArgs executing = Hooks.RaiseExecuting(raSender, q, query);
        if (executing != null)
        {
            Hooks.ReplyLegacy(__instance, $"{command}#{executing.Response}", executing.IsSuccess);
            return false;
        }

        if (CommandManager.TryExecute(CommandType.RemoteAdmin, raSender, query[0], CommandLine.Tail(query), q, out string commandResponse, out bool commandSuccess))
        {
            Hooks.ReplyLegacy(__instance, $"{command}#{commandResponse}", commandSuccess);
            return false;
        }

#if SERVER_LE_8
        if (command == "REQUEST_DATA" && query.Length >= 2)
        {
            if (query[1].Equals("PLAYER_LIST", StringComparison.OrdinalIgnoreCase))
            {
                Hooks.SendLegacyPlayerList(__instance, query, q);
                return false;
            }

            if (query.Length >= 3 && query[1].Equals("PLAYER", StringComparison.OrdinalIgnoreCase))
            {
                string targetIdStr = query[2].Contains(".") ? query[2].Split('.')[0] : query[2];
                PlayerWrapper target = Hooks.Resolve(targetIdStr).FirstOrDefault();

                if (target == null)
                {
                    Hooks.ReplyLegacy(__instance, $"REQUEST_DATA:PLAYER#Player with id {(!string.IsNullOrEmpty(targetIdStr) ? targetIdStr : "[null]")} not found!", false, !Hooks.IsSilent(query));
                    return false;
                }

                string roleString = "null";
                if (target.ServerRoles != null)
                {
#if SERVER_LE_6
                    roleString = target.ServerRoles.GetColoredRoleString();
#elif SERVER_GE_7 && SERVER_LE_8
                    roleString = target.ServerRoles.GetColoredRoleString(false);
#endif
                }

                string className = (target.CharacterClassManager != null && target.CharacterClassManager.klasy != null && target.CharacterClassManager.curClass >= 0 && target.CharacterClassManager.curClass < target.CharacterClassManager.klasy.Length)
                    ? target.CharacterClassManager.klasy[target.CharacterClassManager.curClass].fullName
                    : target.RoleType.ToString();

                PlayerWrapper senderPlayer = __instance != null ? PlayerWrapper.Get(__instance.gameObject) : null;
                string displayNick = target.GetRemoteAdminNickname(senderPlayer);

                string text5 = string.Empty;
                text5 += "Nickname: " + displayNick;
                text5 += "\nPlayer ID: " + target.Id;
                text5 += "\nServer role: " + roleString;
                text5 += "\nClass: " + className;
                text5 += "\nHP: " + (target.PlayerStats != null ? target.PlayerStats.health.ToString() : "0");

                Hooks.ReplyLegacy(__instance, $"REQUEST_DATA:PLAYER#{text5}", true, !Hooks.IsSilent(query));
                return false;
            }
        }
#endif

        if (!Hooks.TryGetHandler(command, out var handler))
        {
            return true;
        }

        List<PlayerWrapper> targets = new();
        string xValue = string.Empty;
        string reason = string.Empty;

        if (query.Length > 1)
        {
            targets = Hooks.Resolve(query[1]);
            if (targets.Count > 0)
            {
                if (query.Length > 2)
                {
                    xValue = query[2];
                    if (query.Length > 3)
                    {
                        reason = string.Join(" ", query.Skip(3).ToArray());
                    }
                }
            }
            else
            {
                xValue = query[1];
                if (query.Length > 2)
                {
                    reason = string.Join(" ", query.Skip(2).ToArray());
                }
            }
        }

        var ctx = new RaContext(__instance, command, xValue, new List<PlayerWrapper>(targets), reason, query);
        handler(ctx);

        if (ctx.IsHandled)
        {
            Hooks.ReplyLegacy(__instance, $"{command}#{ctx.ReplyMessage}", ctx.ReplySuccess);
            return false;
        }

        if (ctx.IsDenied)
        {
            Hooks.ReplyLegacy(__instance, $"{command}#{ctx.DenialReason}", false);
            return false;
        }

        if (ctx.Denied.Count > 0)
        {
            if (ctx.Targets.Count == 0)
            {
                Hooks.ReplyLegacy(__instance, $"{command}#{ctx.Denied.Values.First()}", false);
                return false;
            }

            query[1] = string.Join(".", ctx.Targets.Select(p => p.Id.ToString()).ToArray());
            q = string.Join(" ", query);
        }

        Hooks.ActiveProgram = command;
        return true;
    }

    public static void Finalizer()
    {
        Hooks.ActiveProgram = null;
        Patches.Player.MutePatch.CurrentIssuer = null;
    }
}
#endif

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
        if (Hooks.IsActive(programName) || !Hooks.TryGetHandler(programName, out var handler) || string.IsNullOrEmpty(playerIds))
        {
            return true;
        }

        var targets = Hooks.Resolve(playerIds);
        if (targets.Count == 0)
        {
            return true;
        }

        var ctx = new RaContext(__instance, programName, xValue, new List<PlayerWrapper>(targets));
        handler(ctx);

        if (ctx.IsHandled)
        {
            __instance.TargetReply(
                __instance.connectionToClient,
                $"{programName}#{ctx.ReplyMessage}",
                ctx.ReplySuccess,
                true,
                string.Empty);
            replySent = true;
            return false;
        }

        if (ctx.Denied.Count == 0)
        {
            Hooks.ActiveProgram = programName;
            return true;
        }

        if (ctx.Targets.Count == 0)
        {
            __instance.TargetReply(
                __instance.connectionToClient,
                $"{programName}#{ctx.Denied.Values.First()}",
                false,
                true,
                string.Empty);
            replySent = true;
            return false;
        }

        playerIds = string.Join(".", ctx.Targets.Select(p => p.Id));
        Hooks.ActiveProgram = programName;
        return true;
    }

    public static void Finalizer()
    {
        Hooks.ActiveProgram = null;
        Patches.Player.MutePatch.CurrentIssuer = null;
    }
}
#endif

#if SERVER_GE_9 && SERVER_LE_10
[HarmonyPatch(typeof(global::RemoteAdmin.CommandProcessor), nameof(global::RemoteAdmin.CommandProcessor.StandardizedQueryModel1))]
public static class RemoteAdminQueryPatch
{
    public static bool Prefix(
        CommandSender sender,
        string programName,
        ref string playerIds,
        string xValue,
        ref bool replySent,
        string arg1 = "")
    {
        if (Hooks.IsActive(programName) || !Hooks.TryGetHandler(programName, out var handler) || string.IsNullOrEmpty(playerIds))
        {
            return true;
        }

        var targets = Hooks.Resolve(playerIds);
        if (targets.Count == 0)
        {
            return true;
        }

        QueryProcessor processor = sender is PlayerCommandSender playerCommandSender
            ? playerCommandSender.Processor
            : null;
        var ctx = new RaContext(processor, programName, xValue, new List<PlayerWrapper>(targets), arg1);
        handler(ctx);

        if (ctx.IsHandled)
        {
            sender.RaReply($"{programName}#{ctx.ReplyMessage}", ctx.ReplySuccess, true, string.Empty);
            replySent = true;
            return false;
        }

        if (ctx.Denied.Count == 0)
        {
            Hooks.ActiveProgram = programName;
            return true;
        }

        if (ctx.Targets.Count == 0)
        {
            sender.RaReply($"{programName}#{ctx.Denied.Values.First()}", false, true, string.Empty);
            replySent = true;
            return false;
        }

        playerIds = string.Join(".", ctx.Targets.Select(p => p.Id));
        Hooks.ActiveProgram = programName;
        return true;
    }

    public static void Finalizer()
    {
        Hooks.ActiveProgram = null;
        Patches.Player.MutePatch.CurrentIssuer = null;
    }
}
#endif

#if SERVER_GE_9 && SERVER_LE_10
[HarmonyPatch(typeof(global::RemoteAdmin.CommandProcessor), nameof(global::RemoteAdmin.CommandProcessor.ProcessQuery))]
public static class RemoteAdminProcessQueryPatch
{
    public static bool Prefix(ref string q, CommandSender sender)
    {
        if (string.IsNullOrEmpty(q) || q.StartsWith("@", StringComparison.Ordinal) || q.StartsWith("$", StringComparison.Ordinal))
        {
            return true;
        }

        string[] query = q.Trim().Split(new char[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
        if (query.Length == 0)
        {
            return true;
        }

        string command = query[0].ToUpper();

        PlayerWrapper raSender = Hooks.GetPlayer(sender);
        RemoteAdminCommandExecutingEventArgs executing = Hooks.RaiseExecuting(raSender, q, query);
        if (executing != null)
        {
            sender.RaReply($"{command}#{executing.Response}", executing.IsSuccess, true, string.Empty);
            return false;
        }

        // [Command] commands run after the event, so plugins blocking the query also block them.
        if (CommandManager.TryExecute(CommandType.RemoteAdmin, raSender, query[0], CommandLine.Tail(query), q, out string commandResponse, out bool commandSuccess))
        {
            sender.RaReply($"{command}#{commandResponse}", commandSuccess, true, string.Empty);
            return false;
        }

#if SERVER_IS_9
        if (command == "REQUEST_DATA" && query.Length >= 2)
        {
            if (query[1].Equals("PLAYER_LIST", StringComparison.OrdinalIgnoreCase))
            {
                string listText = "\n";
                PlayerWrapper senderPlayer = sender is PlayerCommandSender pcs ? PlayerWrapper.Get(pcs.Processor.gameObject) : null;
                foreach (PlayerWrapper p in PlayerWrapper.List)
                {
                    if (p == null || p.GameObject == null)
                    {
                        continue;
                    }

                    string prefix = string.Empty;
                    if (p.ServerRoles != null)
                    {
                        prefix = p.ServerRoles.RaEverywhere ? "[~] " : (p.ServerRoles.Staff ? "[@] " : (p.ServerRoles.RemoteAdmin ? "[RA] " : string.Empty));
                    }

                    string displayNick = p.GetRemoteAdminNickname(senderPlayer).Replace("\n", string.Empty).Replace("<", string.Empty).Replace(">", string.Empty);
                    string ovr = p.ServerRoles != null && p.ServerRoles.OverwatchEnabled ? "<OVRM>" : string.Empty;
                    listText += $"{prefix}({p.Id}) {displayNick}{ovr}\n";
                }

                sender.RaReply($"REQUEST_DATA:PLAYER_LIST#{listText}", true, !Hooks.IsSilent(query), string.Empty);
                return false;
            }

            if (query.Length >= 3 && query[1].Equals("PLAYER", StringComparison.OrdinalIgnoreCase))
            {
                string targetIdStr = query[2].Contains(".") ? query[2].Split('.')[0] : query[2];
                PlayerWrapper target = Hooks.Resolve(targetIdStr).FirstOrDefault();

                if (target == null)
                {
                    sender.RaReply($"REQUEST_DATA:PLAYER#Player with id {(!string.IsNullOrEmpty(targetIdStr) ? targetIdStr : "[null]")} not found!", false, !Hooks.IsSilent(query), string.Empty);
                    return false;
                }

                string roleString = target.ServerRoles != null ? target.ServerRoles.GetColoredRoleString(false) : "null";
                string className = target.RoleType.ToString();

                PlayerWrapper senderPlayer = sender is PlayerCommandSender pcs ? PlayerWrapper.Get(pcs.Processor.gameObject) : null;
                string displayNick = target.GetRemoteAdminNickname(senderPlayer);

                string text5 = string.Empty;
                text5 += "Nickname: " + displayNick;
                text5 += "\nPlayer ID: " + target.Id;
                text5 += "\nServer role: " + roleString;
                text5 += "\nClass: " + className;
                text5 += "\nHP: " + (target.PlayerStats != null ? target.PlayerStats.health.ToString() : "0");

                sender.RaReply($"REQUEST_DATA:PLAYER#{text5}", true, !Hooks.IsSilent(query), string.Empty);
                return false;
            }
        }
#endif

        if (!Hooks.TryGetHandler(command, out var handler))
        {
            return true;
        }

        List<PlayerWrapper> targets = new();
        string xValue = string.Empty;
        string reason = string.Empty;

        if (query.Length > 1)
        {
            targets = Hooks.Resolve(query[1]);
            if (targets.Count > 0)
            {
                if (query.Length > 2)
                {
                    xValue = query[2];
                    if (query.Length > 3)
                    {
                        reason = string.Join(" ", query.Skip(3).ToArray());
                    }
                }
            }
            else
            {
                xValue = query[1];
                if (query.Length > 2)
                {
                    reason = string.Join(" ", query.Skip(2).ToArray());
                }
            }
        }

        QueryProcessor processor = sender is PlayerCommandSender playerCommandSender
            ? playerCommandSender.Processor
            : null;

        var ctx = new RaContext(processor, command, xValue, new List<PlayerWrapper>(targets), reason, query);
        handler(ctx);

        if (ctx.IsHandled)
        {
            sender.RaReply($"{command}#{ctx.ReplyMessage}", ctx.ReplySuccess, true, string.Empty);
            return false;
        }

        if (ctx.IsDenied)
        {
            sender.RaReply($"{command}#{ctx.DenialReason}", false, true, string.Empty);
            return false;
        }

        if (ctx.Denied.Count == 0)
        {
            Hooks.ActiveProgram = command;
            return true;
        }

        if (ctx.Targets.Count == 0)
        {
            sender.RaReply($"{command}#{ctx.Denied.Values.First()}", false, true, string.Empty);
            return false;
        }

        query[1] = string.Join(".", ctx.Targets.Select(p => p.Id));
        q = string.Join(" ", query);
        Hooks.ActiveProgram = command;
        return true;
    }

    public static void Finalizer()
    {
        Hooks.ActiveProgram = null;
        Patches.Player.MutePatch.CurrentIssuer = null;
    }
}
#endif

#if SERVER_GE_11
[HarmonyPatch(typeof(global::RemoteAdmin.CommandProcessor), nameof(global::RemoteAdmin.CommandProcessor.ProcessQuery))]
public static class RemoteAdminProcessQueryPatch
{
    public static bool Prefix(ref string q, CommandSender sender)
    {
        if (string.IsNullOrEmpty(q) || q.StartsWith("@", StringComparison.Ordinal) || q.StartsWith("$", StringComparison.Ordinal))
        {
            return true;
        }

        string[] query = q.Trim().Split(global::RemoteAdmin.QueryProcessor.SpaceArray, 512, StringSplitOptions.RemoveEmptyEntries);
        if (query.Length == 0)
        {
            return true;
        }

        string command = query[0].ToUpperInvariant();

        PlayerWrapper raSender = Hooks.GetPlayer(sender);
        RemoteAdminCommandExecutingEventArgs executing = Hooks.RaiseExecuting(raSender, q, query);
        if (executing != null)
        {
            sender.RaReply($"{command}#{executing.Response}", executing.IsSuccess, true, string.Empty);
            return false;
        }

        // [Command] commands run after the event, so plugins blocking the query also block them.
        if (CommandManager.TryExecute(CommandType.RemoteAdmin, raSender, query[0], CommandLine.Tail(query), q, out string commandResponse, out bool commandSuccess))
        {
            sender.RaReply($"{command}#{commandResponse}", commandSuccess, true, string.Empty);
            return false;
        }

        if (!Hooks.TryGetHandler(command, out var handler))
        {
            return true;
        }

        List<PlayerWrapper> targets = new();
        string xValue = string.Empty;
        string reason = string.Empty;

        if (query.Length > 1)
        {
            var segment = new ArraySegment<string>(query, 1, query.Length - 1);
            targets = Hooks.Resolve(segment, out string[] newargs);
            if (newargs != null && newargs.Length > 0)
            {
                xValue = newargs[0];
                if (newargs.Length > 1)
                {
                    reason = string.Join(" ", newargs.Skip(1));
                }
            }
            else if (targets.Count == 0)
            {
                xValue = query[1];
                if (query.Length > 2)
                {
                    reason = string.Join(" ", query.Skip(2));
                }
            }
        }

        QueryProcessor processor = null;
        if (sender is PlayerCommandSender playerCommandSender)
        {
#if SERVER_IS_11
            processor = playerCommandSender.Processor;
#elif SERVER_GE_12
            processor = playerCommandSender.ReferenceHub.queryProcessor;
#endif
        }

        var ctx = new RaContext(processor, command, xValue, new List<PlayerWrapper>(targets), reason, query);
        handler(ctx);

        if (ctx.IsHandled)
        {
            sender.RaReply($"{command}#{ctx.ReplyMessage}", ctx.ReplySuccess, true, string.Empty);
            return false;
        }

        if (ctx.IsDenied)
        {
            sender.RaReply($"{command}#{ctx.DenialReason}", false, true, string.Empty);
            return false;
        }

        if (ctx.Denied.Count > 0)
        {
            if (ctx.Targets.Count == 0)
            {
                sender.RaReply($"{command}#{ctx.Denied.Values.First()}", false, true, string.Empty);
                return false;
            }

            query[1] = string.Join(".", ctx.Targets.Select(p => p.Id));
            q = string.Join(" ", query);
        }

        Hooks.ActiveProgram = command;
        return true;
    }

    public static void Finalizer()
    {
        Hooks.ActiveProgram = null;
        Patches.Player.MutePatch.CurrentIssuer = null;
    }
}

[HarmonyPatch(typeof(CommandSystem.RemoteAdminCommandHandler), nameof(CommandSystem.RemoteAdminCommandHandler.LoadGeneratedCommands))]
public static class RemoteAdminLoadGeneratedCommandsPatch
{
    public static void Postfix(CommandSystem.RemoteAdminCommandHandler __instance)
    {
        Hooks.ReRegisterAllCustomCommands(__instance);
    }
}

internal sealed class CustomRaCommand : CommandSystem.ICommand, CommandSystem.IUsageProvider
{
    public CustomRaCommand(
        string command,
        string description,
        string[] usage,
        string[] aliases,
        CommandSystem.ICommand innerCommand = null)
    {
        this.Command = command;
        this.Description = description;
        this.Usage = usage;
        this.Aliases = aliases;
        this.InnerCommand = innerCommand;
    }

    public string Command { get; }

    public string[] Aliases { get; }

    public string Description { get; }

    public string[] Usage { get; }

    internal CommandSystem.ICommand InnerCommand { get; }

    public bool Execute(ArraySegment<string> arguments, CommandSystem.ICommandSender sender, out string response)
    {
        if (this.InnerCommand != null)
        {
            return this.InnerCommand.Execute(arguments, sender, out response);
        }

        response = "Done!";
        return true;
    }
}

[HarmonyPatch(typeof(NicknameSync), nameof(NicknameSync.CombinedName), MethodType.Getter)]
public static class NicknameSyncCombinedNamePatch
{
    public static void Postfix(NicknameSync __instance, ref string __result)
    {
        if (__instance == null)
        {
            return;
        }

        var player = PlayerWrapper.Get(__instance.gameObject);
        if (player == null)
        {
            return;
        }

        string fake = player.FakeNickname;
        if (!string.IsNullOrEmpty(fake) && fake != player.Nickname)
        {
            __result = $"{player.Nickname} ({fake})";
        }
    }
}
#endif
