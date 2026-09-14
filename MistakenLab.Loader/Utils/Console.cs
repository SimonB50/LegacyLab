namespace MistakenLab.Loader.Utils
{
    using System;

    /// <summary>
    /// Utilities for interacting with server console.
    /// </summary>
    public static class Console
    {
        /// <summary>
        /// Writes a message to the server console.
        /// </summary>
        /// <param name="message">Message to be sent.</param>
        /// <param name="color">Message color, only applicable on versions where it's supported.</param>
        public static void AddLog(string message, ConsoleColor color = ConsoleColor.Gray)
        {
#if SERVER_IS_5
            ServerConsole.AddLog(message);
#elif SERVER_IS_13
            ServerConsole.AddLog(message, color);
#endif
        }
    }
}
