using System;
using System.IO;

using LegacyLab.API.Features;

namespace LegacyLab.API.Loader;

public static class PathManager
{
    public static DirectoryInfo Root { get; private set; }

    public static DirectoryInfo Global { get; private set; }

    public static DirectoryInfo GlobalPlugins { get; private set; }

    public static DirectoryInfo GlobalDependencies { get; private set; }

    public static DirectoryInfo GlobalConfigs { get; private set; }

    public static void Initialize()
    {
        Root = CreateDir(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "LegacyLab"));

        Global = CreateDir(Path.Combine(Root.FullName, "global"));

        GlobalPlugins = CreateDir(Path.Combine(Global.FullName, "plugins"));
        GlobalDependencies = CreateDir(Path.Combine(Global.FullName, "dependencies"));
        GlobalConfigs = CreateDir(Path.Combine(Global.FullName, "configs"));

        ConsoleLogger.Info($"Paths initialized — root: {Root.FullName}");
    }

    private static DirectoryInfo CreateDir(string path)
    {
        Directory.CreateDirectory(path);
        return new DirectoryInfo(path);
    }
}
