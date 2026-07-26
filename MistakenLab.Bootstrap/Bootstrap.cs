// -----------------------------------------------------------------------
// <copyright file="Bootstrap.cs" company="Exiled Team">
// Copyright (c) Exiled Team. All rights reserved.
// Licensed under the CC BY-SA 3.0 license.
// </copyright>
// -----------------------------------------------------------------------

namespace MistakenLab.Bootstrap
{
    using System;
    using System.IO;
    using System.Reflection;

    using NorthwoodLib;

    /// <summary>
    /// The assembly loader class for MistakenLab.
    /// </summary>
    public sealed class Bootstrap
    {
        /// <summary>
        /// Gets a value indicating whether MistakenLab has already been loaded or not.
        /// </summary>
        public static bool IsLoaded { get; private set; }

        /// <summary>
        /// Internally called loading method.
        /// </summary>
        public static void Load()
        {
            if (IsLoaded)
            {
                ServerConsole.AddLog("[MistakenLab.Bootstrap] MistakenLab has already been loaded!", ConsoleColor.DarkRed);
                return;
            }

            try
            {
                ServerConsole.AddLog("[MistakenLab.Bootstrap] MistakenLab is loading...", ConsoleColor.DarkRed);

                string rootPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "MistakenLab");

                if (Environment.CurrentDirectory.Contains("testing", StringComparison.OrdinalIgnoreCase))
                    rootPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "MistakenLab-Testing");

                string dependenciesPath = Path.Combine(rootPath, "Plugins", "dependencies");

                if (!Directory.Exists(rootPath))
                    Directory.CreateDirectory(rootPath);

                if (!File.Exists(Path.Combine(rootPath, "MistakenLab.Loader.dll")))
                {
                    ServerConsole.AddLog($"[MistakenLab.Bootstrap] MistakenLab.Loader.dll was not found, MistakenLab won't be loaded!", ConsoleColor.DarkRed);
                    return;
                }

                /*if (!File.Exists(Path.Combine(dependenciesPath, "MistakenLab.API.dll")))
                {
                    ServerConsole.AddLog($"[MistakenLab.Bootstrap] MistakenLab.API.dll was not found, MistakenLab won't be loaded!", ConsoleColor.DarkRed);
                    return;
                }*/

                if (!File.Exists(Path.Combine(dependenciesPath, "YamlDotNet.dll")))
                {
                    ServerConsole.AddLog($"[MistakenLab.Bootstrap] YamlDotNet.dll was not found, MistakenLab won't be loaded!", ConsoleColor.DarkRed);
                    return;
                }

                Assembly.Load(File.ReadAllBytes(Path.Combine(rootPath, "MistakenLab.Loader.dll")))
                    .GetType("MistakenLab.Loader.Loader")
                    .GetMethod("Run")
                    ?.Invoke(
                        null,
                        new object[]
                        {
                            new[]
                            {
                                // Assembly.Load(File.ReadAllBytes(Path.Combine(dependenciesPath, "MistakenLab.API.dll"))),
                                Assembly.Load(File.ReadAllBytes(Path.Combine(dependenciesPath, "YamlDotNet.dll"))),
                            },
                        });

                IsLoaded = true;
            }
            catch (Exception exception)
            {
                ServerConsole.AddLog($"[MistakenLab.Bootstrap] MistakenLab loading error: {exception}", ConsoleColor.DarkRed);
            }
        }
    }
}
