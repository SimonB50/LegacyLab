namespace MistakenLab.API.Features
{
    using System;

    using JetBrains.Annotations;

    /// <summary>
    /// Utilities for interacting with server console.
    /// </summary>
    public static class ConsoleLogger
    {
        /// <summary>
        /// Writes a message to the server console.
        /// </summary>
        /// <param name="message">Message to be logged to the console.</param>
        /// <param name="color">Message color, only applicable on versions where it's supported.</param>
        public static void AddLog(string message, ConsoleColor color = ConsoleColor.Gray)
        {
#if SERVER_IS_5 || SERVER_IS_6 || SERVER_IS_7 ||  SERVER_IS_8 || SERVER_IS_9
            ServerConsole.AddLog($"{message} LOGTYPE-{(int)color}");
#elif SERVER_IS_10 || SERVER_IS_13
            ServerConsole.AddLog(message, color);
#endif
        }

        /// <summary>
        /// Log a white info message to the console.
        /// </summary>
        /// <param name="message">Message to be logged to the console.</param>
        /// <param name="prefix">Prefix to be placed before the message.</param>
        public static void Info(string message, string prefix = "MistakenLab")
        {
            AddLog($"[{prefix}] [INFO] {message}", ConsoleColor.White);
        }

        /// <summary>
        /// Log a yellow warn message to the console.
        /// </summary>
        /// <param name="message">Message to be logged to the console.</param>
        /// <param name="prefix">Prefix to be placed before the message.</param>
        public static void Warn(string message, string prefix = "MistakenLab")
        {
            AddLog($"[{prefix}] [WARN] {message}", ConsoleColor.Yellow);
        }

        /// <summary>
        /// Log a red error message to the console.
        /// </summary>
        /// <param name="message">Message to be logged to the console.</param>
        /// <param name="prefix">Prefix to be placed before the message.</param>
        public static void Error(string message, string prefix = "MistakenLab")
        {
            AddLog($"[{prefix}] [ERROR] {message}", ConsoleColor.Red);
        }
    }
}
