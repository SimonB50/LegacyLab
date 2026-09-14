namespace MistakenLab.Loader
{
    using System;
    using System.Reflection;

    /// <summary>
    /// Used to handle plugins.
    /// </summary>
    public static class Loader
    {
        /// <summary>
        /// Runs the plugin manager, by loading all dependencies, plugins, configs and then enables all plugins.
        /// </summary>
        /// <param name="dependencies">The dependencies that could have been loaded by MistakenLib.Bootstrap.</param>
        public static void Run(Assembly[] dependencies = null)
        {
            Utils.Console.AddLog("Welcome to MistakenLab", ConsoleColor.Green);
            Utils.Console.AddLog($"Game version: {Utils.Version.Get()}", ConsoleColor.Green);
        }
    }
}
