using System;

using HarmonyLib;

using MistakenLab.API.Features;

namespace MistakenLab.API.Loader;

public class HarmonyManager
{
    private static Harmony _harmonyInstance;

    public static void Initialize()
    {
        try
        {
            _harmonyInstance = new Harmony($"mistakenlab.{DateTime.UtcNow.Ticks}");
            _harmonyInstance.PatchAll();
        }
        catch (Exception e)
        {
            ConsoleLogger.Error($"Error on patch harmony: {e.Message} -- {e.StackTrace}");
        }
    }
}
