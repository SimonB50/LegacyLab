using System.Collections.Generic;
using System.Text;
using System.Threading;

using HarmonyLib;

#if SERVER_LE_8
using System.Linq;
using System.Reflection;
#endif

namespace LegacyLab.API.Events.Patches.Server;

/// <summary>
/// Collects what the game prints while <see cref="Features.Wrappers.Server.ExecuteCommand(string)"/> or
/// <see cref="Features.Wrappers.Server.ExecuteRemoteAdminCommand(string)"/> runs a command. Only output printed
/// synchronously on the calling (main) thread is collected; nested executions each get their own copy, and the outer
/// one also sees the inner output.
/// </summary>
internal static class CommandOutputCapture
{
    private static readonly List<StringBuilder> Buffers = new();

    private static int _threadId = -1;

    /// <summary>Gets the number of executions currently collecting output.</summary>
    internal static int Depth { get; private set; }

#if SERVER_LE_8
    /// <summary>
    /// Gets or sets the host's <c>QueryProcessor</c> while it runs a Remote Admin command for the server (v5-v8); its
    /// replies are collected instead of sent, and its permission checks pass.
    /// </summary>
    internal static global::RemoteAdmin.QueryProcessor HostProcessor { get; set; }
#endif

    internal static void Begin()
    {
        if (Depth == 0)
            _threadId = Thread.CurrentThread.ManagedThreadId;

        Buffers.Add(new StringBuilder());
        Depth++;
    }

    internal static string End()
    {
        if (Depth == 0)
            return string.Empty;

        Depth--;
        StringBuilder buffer = Buffers[Depth];
        Buffers.RemoveAt(Depth);
        if (Depth == 0)
            _threadId = -1;

        return buffer.ToString();
    }

    internal static void Append(string text)
    {
        if (Depth == 0 || text == null || Thread.CurrentThread.ManagedThreadId != _threadId)
            return;

        for (int i = 0; i < Buffers.Count; i++)
        {
            StringBuilder buffer = Buffers[i];
            if (buffer.Length > 0)
                buffer.Append('\n');

            buffer.Append(text);
        }
    }
}

/// <summary>
/// Every line the server console prints goes through <c>ServerConsole.AddLog</c> (v8+; on v5-v7 only part of it).
/// Kept as small as possible: it runs for every log line.
/// </summary>
[HarmonyPatch(typeof(ServerConsole), nameof(ServerConsole.AddLog))]
public static class CommandOutputCapturePatch
{
    public static void Prefix(string q)
    {
        if (CommandOutputCapture.Depth != 0)
            CommandOutputCapture.Append(q);
    }
}

#if SERVER_LE_8
/// <summary>
/// v5-v8: collects the replies of the host's <c>QueryProcessor</c> while it runs a Remote Admin command for the server,
/// instead of sending them to the host's (nonexistent) client.
/// </summary>
#if SERVER_LE_7
[HarmonyPatch(typeof(global::RemoteAdmin.QueryProcessor), nameof(global::RemoteAdmin.QueryProcessor.CallTargetReply))]
#else
[HarmonyPatch(typeof(global::RemoteAdmin.QueryProcessor), nameof(global::RemoteAdmin.QueryProcessor.TargetReply))]
#endif
public static class HostRemoteAdminReplyPatch
{
    public static bool Prefix(global::RemoteAdmin.QueryProcessor __instance, string content)
    {
        if (CommandOutputCapture.HostProcessor == null || CommandOutputCapture.HostProcessor != __instance)
            return true;

        CommandOutputCapture.Append(content);
        return false;
    }
}
#endif

#if SERVER_GE_6 && SERVER_LE_8
/// <summary>
/// v6-v8: lets the host's <c>QueryProcessor</c> pass every Remote Admin permission check while it runs a command for the
/// server (the server console has full permissions on v9+ as well). v8 already lets the host through; v6-v7 do not.
/// </summary>
[HarmonyPatch]
public static class HostRemoteAdminPermissionsPatch
{
    public static IEnumerable<MethodBase> TargetMethods() =>
        typeof(global::RemoteAdmin.QueryProcessor)
            .GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly)
            .Where(method => method.Name == nameof(global::RemoteAdmin.QueryProcessor.CheckPermissions) && method.ReturnType == typeof(bool))
            .Cast<MethodBase>();

    public static bool Prefix(global::RemoteAdmin.QueryProcessor __instance, ref bool __result)
    {
        if (CommandOutputCapture.HostProcessor == null || CommandOutputCapture.HostProcessor != __instance)
            return true;

        __result = true;
        return false;
    }
}
#endif
