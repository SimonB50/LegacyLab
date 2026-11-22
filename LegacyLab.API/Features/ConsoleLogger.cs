using System;
using System.Reflection;
using System.Runtime.CompilerServices;

namespace LegacyLab.API.Features;

/// <summary>
/// Utilities for interacting with server console.
/// </summary>
public static class ConsoleLogger
{
    /// <summary>
    /// The default prefix used by the framework itself.
    /// </summary>
    public const string DefaultPrefix = "LegacyLab";

    /// <summary>
    /// Writes a message to the server console.
    /// </summary>
    /// <param name="message">Message to be logged to the console.</param>
    /// <param name="color">Message color, only applicable on versions where it's supported.</param>
    public static void AddLog(string message, ConsoleColor color = ConsoleColor.Gray)
    {
#if SERVER_LE_9
        ServerConsole.AddLog($"{message} LOGTYPE-{(int)color}");
#elif SERVER_GE_10
        ServerConsole.AddLog(message, color);
#endif
    }

    /// <summary>
    /// Log a white info message to the console.
    /// </summary>
    /// <param name="message">Message to be logged to the console.</param>
    /// <param name="prefix">Prefix to be placed before the message. Defaults to the calling assembly name.</param>
    [MethodImpl(MethodImplOptions.NoInlining)]
    public static void Info(string message, string prefix = null)
        => Log("INFO", message, ConsoleColor.White, prefix, Assembly.GetCallingAssembly());

    /// <summary>
    /// Log a yellow debug message to the console.
    /// </summary>
    /// <param name="message">Message to be logged to the console.</param>
    /// <param name="prefix">Prefix to be placed before the message. Defaults to the calling assembly name.</param>
    /// <param name="sendLog">If <c>false</c>, the message is not logged.</param>
    [MethodImpl(MethodImplOptions.NoInlining)]
    public static void Debug(string message, string prefix = null, bool sendLog = true)
    {
        if (sendLog)
            Log("DEBUG", message, ConsoleColor.Yellow, prefix, Assembly.GetCallingAssembly());
    }

    /// <summary>
    /// Log a yellow warn message to the console.
    /// </summary>
    /// <param name="message">Message to be logged to the console.</param>
    /// <param name="prefix">Prefix to be placed before the message. Defaults to the calling assembly name.</param>
    [MethodImpl(MethodImplOptions.NoInlining)]
    public static void Warn(string message, string prefix = null)
        => Log("WARN", message, ConsoleColor.Yellow, prefix, Assembly.GetCallingAssembly());

    /// <summary>
    /// Log a red error message to the console.
    /// </summary>
    /// <param name="message">Message to be logged to the console.</param>
    /// <param name="prefix">Prefix to be placed before the message. Defaults to the calling assembly name.</param>
    [MethodImpl(MethodImplOptions.NoInlining)]
    public static void Error(string message, string prefix = null)
        => Log("ERROR", message, ConsoleColor.Red, prefix, Assembly.GetCallingAssembly());

    private static void Log(string level, string message, ConsoleColor color, string prefix, Assembly caller)
    {
        prefix ??= caller == typeof(ConsoleLogger).Assembly ? DefaultPrefix : caller.GetName().Name;
        AddLog($"[{prefix}] [{level}] {message}", color);
    }
}
