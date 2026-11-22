using System;
using System.Threading;

namespace LegacyLab.API.Features;

/// <summary>
/// Utilities for interacting with server console.
/// </summary>
public static class ConsoleLogger
{
    /// <summary>
    /// The default prefix placed before every message.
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
    /// <param name="prefix">Prefix to be placed before the message.</param>
    public static void Info(string message, string prefix = DefaultPrefix)
    {
        AddLog($"[{prefix}] [INFO] {message}", ConsoleColor.White);
    }

    /// <summary>
    /// Log a yellow debug message to the console.
    /// </summary>
    /// <param name="message">Message to be logged to the console.</param>
    /// <param name="prefix">Prefix to be placed before the message.</param>
    /// <param name="sendLog">If <c>false</c>, the message is not logged.</param>
    public static void Debug(string message, string prefix = DefaultPrefix, bool sendLog = true)
    {
        if (!sendLog)
            return;

        AddLog($"[{prefix}] [DEBUG] {message}", ConsoleColor.Yellow);
    }

    /// <summary>
    /// Log a yellow warn message to the console.
    /// </summary>
    /// <param name="message">Message to be logged to the console.</param>
    /// <param name="prefix">Prefix to be placed before the message.</param>
    public static void Warn(string message, string prefix = DefaultPrefix)
    {
        AddLog($"[{prefix}] [WARN] {message}", ConsoleColor.Yellow);
    }

    /// <summary>
    /// Log a red error message to the console.
    /// </summary>
    /// <param name="message">Message to be logged to the console.</param>
    /// <param name="prefix">Prefix to be placed before the message.</param>
    public static void Error(string message, string prefix = DefaultPrefix)
    {
        AddLog($"[{prefix}] [ERROR] {message}", ConsoleColor.Red);
    }
}
