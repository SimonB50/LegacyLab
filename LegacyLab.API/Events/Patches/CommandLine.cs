using System;

namespace LegacyLab.API.Events.Patches;

/// <summary>
/// Splits a command line the way the game does: by spaces, ignoring empty entries.
/// </summary>
internal static class CommandLine
{
    private static readonly char[] Space = { ' ' };

    public static string[] Split(string line) =>
        string.IsNullOrEmpty(line) ? new string[0] : line.Trim().Split(Space, StringSplitOptions.RemoveEmptyEntries);

    public static string[] Tail(string[] parts)
    {
        if (parts.Length <= 1)
            return new string[0];

        string[] tail = new string[parts.Length - 1];
        Array.Copy(parts, 1, tail, 0, tail.Length);
        return tail;
    }
}
