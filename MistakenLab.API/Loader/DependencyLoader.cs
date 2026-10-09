using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;

using MistakenLab.API.Features;

namespace MistakenLab.API.Loader;

public static class DependencyLoader
{
    public static HashSet<Assembly> Dependencies { get; } = new();

    public static void LoadFrom(DirectoryInfo directory)
    {
        foreach (FileInfo file in directory.GetFiles("*.dll", SearchOption.AllDirectories))
        {
            try
            {
                string name = AssemblyName.GetAssemblyName(file.FullName).Name;

                if (AppDomain.CurrentDomain.GetAssemblies().Any(a => a.GetName().Name == name))
                    continue;

                Assembly assembly = Assembly.Load(File.ReadAllBytes(file.FullName));
                Dependencies.Add(assembly);
                ConsoleLogger.Info($"Loaded dependency: {assembly.GetName().Name}");
            }
            catch (Exception e)
            {
                ConsoleLogger.Error($"Failed to load dependency '{file.FullName}': {e}");
            }
        }
    }
}
