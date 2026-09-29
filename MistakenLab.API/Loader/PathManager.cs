using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

using MistakenLab.API.Features;

namespace MistakenLab.API.Loader;

public static class PathManager
{
    public static DirectoryInfo Root { get; private set; }

    public static DirectoryInfo Global { get; private set; }

    public static DirectoryInfo Port { get; private set; }

    public static DirectoryInfo GlobalPlugins { get; private set; }

    public static DirectoryInfo GlobalDependencies { get; private set; }

    public static DirectoryInfo GlobalConfigs { get; private set; }

    public static DirectoryInfo PortPlugins { get; private set; }

    public static DirectoryInfo PortDependencies { get; private set; }

    public static DirectoryInfo PortConfigs { get; private set; }

    public static void Initialize(int port)
    {
        Root = CreateDir(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "AlphaAPI"));

        Global = CreateDir(Path.Combine(Root.FullName, "global"));
        Port = CreateDir(Path.Combine(Root.FullName, port.ToString()));

        GlobalPlugins = CreateDir(Path.Combine(Global.FullName, "plugins"));
        GlobalDependencies = CreateDir(Path.Combine(Global.FullName, "dependencies"));
        GlobalConfigs = CreateDir(Path.Combine(Global.FullName, "configs"));

        PortPlugins = CreateDir(Path.Combine(Port.FullName, "plugins"));
        PortDependencies = CreateDir(Path.Combine(Port.FullName, "dependencies"));
        PortConfigs = CreateDir(Path.Combine(Port.FullName, "configs"));

        ConsoleLogger.Info($"Paths initialized — root: {Root.FullName}");
    }

    private static DirectoryInfo CreateDir(string path)
    {
        Directory.CreateDirectory(path);
        return new DirectoryInfo(path);
    }
}
