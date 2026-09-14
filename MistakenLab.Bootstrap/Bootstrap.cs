namespace MistakenLab.Bootstrap
{
    using System;
    using System.IO;
    using System.Reflection;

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
                ServerConsole.AddLog("[MistakenLab.Bootstrap] MistakenLab has already been loaded!");
                return;
            }

            try
            {
                ServerConsole.AddLog("[MistakenLab.Bootstrap] MistakenLab is loading...");

                string rootPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "MistakenLab");

                string dependenciesPath = Path.Combine(Path.Combine(rootPath, "Plugins"), "dependencies");

                if (!Directory.Exists(rootPath))
                    Directory.CreateDirectory(rootPath);

                if (!File.Exists(Path.Combine(rootPath, "MistakenLab.Loader.dll")))
                {
                    ServerConsole.AddLog($"[MistakenLab.Bootstrap] MistakenLab.Loader.dll was not found, MistakenLab won't be loaded!");
                    return;
                }

                /*if (!File.Exists(Path.Combine(dependenciesPath, "MistakenLab.API.dll")))
                {
                    ServerConsole.AddLog($"[MistakenLab.Bootstrap] MistakenLab.API.dll was not found, MistakenLab won't be loaded!", ConsoleColor.DarkRed);
                    return;
                }*/

                if (!File.Exists(Path.Combine(dependenciesPath, "YamlDotNet.dll")))
                {
                    ServerConsole.AddLog($"[MistakenLab.Bootstrap] YamlDotNet.dll was not found, MistakenLab won't be loaded!");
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
                ServerConsole.AddLog($"[MistakenLab.Bootstrap] MistakenLab loading error: {exception}");
            }
        }
    }
}
