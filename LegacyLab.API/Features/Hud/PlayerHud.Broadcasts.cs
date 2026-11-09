#if SERVER_GE_8 && SERVER_LE_9
using System;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;

using HarmonyLib;

using LegacyLab.API.Features.Wrappers;

#if SERVER_IS_8
using UnityEngine.Networking;
#else
using Mirror;
#endif

namespace LegacyLab.API.Features.Hud;

/// <summary>
/// <see cref="HudMode.Broadcast"/> backend (v8-v9): the HUD is one long broadcast that replaces the client's queue.
/// </summary>
public sealed partial class PlayerHud
{
    private const uint BroadcastDuration = 300;
    private const int MaxBroadcastLength = 3072;

    // Must stay below BroadcastDuration so the broadcast is refreshed before the client drops it.
    private const float BroadcastKeepAlive = 240f;

    private readonly GameBroadcastQueue _gameBroadcasts = new();
    private bool _oversizeReported;

    private float BackendKeepAliveInterval => BroadcastKeepAlive;

    /// <summary>
    /// Gets a value indicating whether the HUD currently owns the player's broadcast area.
    /// </summary>
    private bool OwnsBroadcastArea => _hasDrawnElements || !string.IsNullOrEmpty(_lastSent);

    /// <summary>
    /// Handles a broadcast sent by the game or another plugin.
    /// </summary>
    /// <param name="text">The broadcast text.</param>
    /// <param name="time">The duration in seconds.</param>
    /// <returns><see langword="true"/> if the HUD shows the broadcast itself and the original must be skipped.</returns>
    internal bool HandleGameBroadcast(string text, uint time)
    {
        bool intercept = OwnsBroadcastArea;
        _gameBroadcasts.Enqueue(text, time, intercept, HudClock.Now);

        if (intercept)
            _isDirty = true;

        return intercept;
    }

    /// <summary>
    /// Handles a request from the game or another plugin to clear the player's broadcasts.
    /// </summary>
    /// <returns><see langword="true"/> if the original must be skipped because it would erase the HUD.</returns>
    internal bool HandleGameBroadcastClear()
    {
        _gameBroadcasts.Clear();

        if (!OwnsBroadcastArea)
            return false;

        _isDirty = true;
        return true;
    }

    private bool BeforeRender(float now)
    {
        if (_gameBroadcasts.Advance(now))
            _isDirty = true;

        return true;
    }

    private string RenderContent(float now, int drawn)
    {
        // Without elements, a broadcast still queued on the client is shown natively; only broadcasts the HUD took
        // over are drawn by it.
        if (drawn == 0 && !_gameBroadcasts.CurrentOwnedByHud)
            return string.Empty;

        return BroadcastRenderer.Render(_gameBroadcasts.CurrentText, RenderBuffer, BroadcastMaxLines, BroadcastSlotSpacing);
    }

    /// <summary>
    /// Sends <paramref name="text"/> to the player as a broadcast replacing their queue, bypassing the HUD (it is
    /// replaced by the next HUD update). Intended for diagnostics.
    /// </summary>
    /// <param name="text">The broadcast text.</param>
    /// <param name="duration">The duration in seconds (1-300).</param>
    /// <returns><see langword="true"/> if the broadcast was sent.</returns>
    public bool ShowRaw(string text, float duration)
    {
        global::Broadcast broadcast = Player.BroadcastComponent;
        var connection = Player.Connection;
        if (broadcast == null || connection == null || Player.IsHost || string.IsNullOrEmpty(text))
            return false;

        uint time = (uint)Math.Max(1, Math.Min(BroadcastDuration, (int)Math.Ceiling(duration)));
        SendUnintercepted(() =>
        {
#if SERVER_IS_8
            broadcast.CallTargetClearElements(connection);
            broadcast.CallTargetAddElement(connection, text, time, false);
#else
            broadcast.TargetClearElements(connection);
            broadcast.TargetAddElement(connection, text, time, false);
#endif
        });

        return true;
    }

    private bool SendContent(string content)
    {
        if (content.Length > MaxBroadcastLength)
        {
            if (!_oversizeReported)
            {
                ConsoleLogger.Warn($"[Hud] HUD of {Player.Nickname} exceeds {MaxBroadcastLength} characters and was not sent.");
                _oversizeReported = true;
            }

            return false;
        }

        _oversizeReported = false;

        global::Broadcast broadcast = Player.BroadcastComponent;
        var connection = Player.Connection;
        if (broadcast == null || connection == null || Player.IsHost)
            return false;

        bool clear = content.Length == 0;
        SendUnintercepted(() =>
        {
#if SERVER_IS_8
            broadcast.CallTargetClearElements(connection);
            if (!clear)
                broadcast.CallTargetAddElement(connection, content, BroadcastDuration, false);
#else
            broadcast.TargetClearElements(connection);
            if (!clear)
                broadcast.TargetAddElement(connection, content, BroadcastDuration, false);
#endif
        });

        // The client's queue is gone; whatever was queued is now drawn by the HUD.
        _gameBroadcasts.MarkAllOwned();
        return true;
    }
}

/// <summary>
/// Lays out the HUD in the broadcast area (v8-v9): a few centered lines rendered by Unity's legacy UI text, which
/// supports only the b, i, size and color tags and cannot position text.
/// </summary>
/// <remarks>
/// A merged game broadcast takes the first lines. Elements follow from the top of the screen (lowest Y); elements
/// with the same Y share lines, in Left, Center, Right order, separated by spaces. Lines beyond the limit are dropped.
/// </remarks>
internal static class BroadcastRenderer
{
    private static readonly Regex Tag = new(@"<(/?)([a-zA-Z-]+)(=[^>]*)?>", RegexOptions.Compiled);
    private static readonly List<string> Lines = new();
    private static readonly List<KeyValuePair<HintElement, string>> Sorted = new();

    /// <summary>
    /// Builds the broadcast text.
    /// </summary>
    /// <param name="gameBroadcast">A merged game broadcast shown first, or <see langword="null"/>.</param>
    /// <param name="elements">Element and resolved text pairs.</param>
    /// <param name="maxLines">The number of lines the broadcast area shows.</param>
    /// <param name="slotSpacing">Spaces between Left, Center and Right parts of a line.</param>
    /// <returns>The broadcast text, or an empty string if nothing is visible.</returns>
    public static string Render(string gameBroadcast, IList<KeyValuePair<HintElement, string>> elements, int maxLines, int slotSpacing)
    {
        Lines.Clear();

        if (!string.IsNullOrEmpty(gameBroadcast))
        {
            foreach (string line in SplitLines(gameBroadcast))
                AddLine(line, maxLines);
        }

        Sorted.Clear();
        Sorted.AddRange(elements);
        Sorted.Sort(CompareByPosition);

        string separator = new(' ', slotSpacing < 1 ? 1 : slotSpacing);
        int index = 0;
        while (index < Sorted.Count && Lines.Count < maxLines)
        {
            // Elements at the same Y form one group that shares lines.
            int end = index + 1;
            while (end < Sorted.Count && Sorted[end].Key.Y == Sorted[index].Key.Y)
                end++;

            AppendGroup(index, end, separator, maxLines);
            index = end;
        }

        return string.Join("\n", Lines.ToArray());
    }

    /// <summary>
    /// Removes tags the legacy UI text cannot render (it would show them literally).
    /// </summary>
    /// <param name="text">Rich text written for the hint system.</param>
    /// <returns>Text with only b, i, size and color tags.</returns>
    public static string Sanitize(string text) => Tag.Replace(text, match =>
    {
        switch (match.Groups[2].Value.ToLowerInvariant())
        {
            case "b":
            case "i":
            case "size":
            case "color":
                return match.Value;
            default:
                return string.Empty;
        }
    });

    private static void AppendGroup(int start, int end, string separator, int maxLines)
    {
        // Split every element of the group into lines, keeping its alignment.
        List<string[]> split = new();
        int lineCount = 0;
        for (int i = start; i < end; i++)
        {
            string[] lines = SplitLines(Sanitize(Sorted[i].Value));
            split.Add(lines);
            if (lines.Length > lineCount)
                lineCount = lines.Length;
        }

        StringBuilder[] slots = { new(), new(), new() };
        for (int line = 0; line < lineCount && Lines.Count < maxLines; line++)
        {
            foreach (StringBuilder slot in slots)
                slot.Length = 0;

            for (int i = start; i < end; i++)
            {
                string[] lines = split[i - start];
                if (line >= lines.Length || lines[line].Length == 0)
                    continue;

                StringBuilder slot = slots[(int)Sorted[i].Key.Alignment];
                if (slot.Length > 0)
                    slot.Append(' ');

                slot.Append(lines[line]);
            }

            StringBuilder composed = new();
            foreach (StringBuilder slot in slots)
            {
                if (slot.Length == 0)
                    continue;

                if (composed.Length > 0)
                    composed.Append(separator);

                composed.Append(slot);
            }

            AddLine(composed.ToString(), maxLines);
        }
    }

    private static void AddLine(string line, int maxLines)
    {
        if (Lines.Count < maxLines)
            Lines.Add(line);
    }

    private static string[] SplitLines(string text) => text.Replace("\r\n", "\n").Split('\n');

    private static int CompareByPosition(KeyValuePair<HintElement, string> a, KeyValuePair<HintElement, string> b)
    {
        int byY = a.Key.Y.CompareTo(b.Key.Y);
        return byY != 0 ? byY : a.Key.Alignment.CompareTo(b.Key.Alignment);
    }
}

/// <summary>
/// Mirrors the client's broadcast queue (v8-v9): broadcasts are shown one after another, each for its duration.
/// Used to merge broadcasts from the game and other plugins into the HUD.
/// </summary>
internal sealed class GameBroadcastQueue
{
    // Client-side limits (Broadcast.AddElement): ignored when longer, when the queue is full or the time is 0.
    private const int MaxLength = 3072;
    private const int MaxQueued = 25;
    private const uint MaxTime = 300;
    private const uint OverlongTime = 10;

    private readonly Queue<Entry> _entries = new();
    private float _currentEndsAt;

    /// <summary>
    /// Gets the text of the broadcast currently on screen, or <see langword="null"/>.
    /// </summary>
    public string CurrentText => _entries.Count > 0 ? _entries.Peek().Text : null;

    /// <summary>
    /// Gets a value indicating whether the current broadcast is drawn by the HUD (the client never queued it, or the
    /// HUD has since cleared the client's queue).
    /// </summary>
    public bool CurrentOwnedByHud => _entries.Count > 0 && _entries.Peek().OwnedByHud;

    /// <summary>
    /// Queues a broadcast the same way the client would.
    /// </summary>
    /// <param name="text">The broadcast text.</param>
    /// <param name="time">The duration in seconds.</param>
    /// <param name="ownedByHud">Whether the HUD draws it instead of the client's own queue.</param>
    /// <param name="now">The current <see cref="HudClock.Now"/>.</param>
    public void Enqueue(string text, uint time, bool ownedByHud, float now)
    {
        if (time < 1 || _entries.Count > MaxQueued || string.IsNullOrEmpty(text) || text.Length > MaxLength)
            return;

        if (time > MaxTime)
            time = OverlongTime;

        if (_entries.Count == 0)
            _currentEndsAt = now + time;

        _entries.Enqueue(new Entry(text.Replace("\\n", "\n"), time, ownedByHud));
    }

    /// <summary>
    /// Removes every queued broadcast.
    /// </summary>
    public void Clear() => _entries.Clear();

    /// <summary>
    /// Marks every queued broadcast as drawn by the HUD. Called after the HUD cleared the client's queue.
    /// </summary>
    public void MarkAllOwned()
    {
        foreach (Entry entry in _entries)
            entry.OwnedByHud = true;
    }

    /// <summary>
    /// Drops broadcasts whose time has passed.
    /// </summary>
    /// <param name="now">The current <see cref="HudClock.Now"/>.</param>
    /// <returns><see langword="true"/> if the current broadcast changed.</returns>
    public bool Advance(float now)
    {
        bool changed = false;

        while (_entries.Count > 0 && _currentEndsAt <= now)
        {
            _entries.Dequeue();
            changed = true;

            if (_entries.Count > 0)
                _currentEndsAt += _entries.Peek().Time;
        }

        return changed;
    }

    private sealed class Entry
    {
        public Entry(string text, uint time, bool ownedByHud)
        {
            Text = text;
            Time = time;
            OwnedByHud = ownedByHud;
        }

        public string Text { get; }

        public uint Time { get; }

        public bool OwnedByHud { get; set; }
    }
}

#pragma warning disable SA1313 // Harmony injects arguments by name (__instance).
/// <summary>
/// Routes broadcasts sent by the game, other plugins or <see cref="Player.Broadcast"/> into the players'
/// <see cref="PlayerHud"/>s (v8-v9), so they neither erase the HUD nor get erased by it.
/// </summary>
internal static class GameBroadcastPatch
{
#if SERVER_IS_8
    private const string TargetAdd = nameof(global::Broadcast.CallTargetAddElement);
    private const string RpcAdd = nameof(global::Broadcast.CallRpcAddElement);
    private const string TargetClear = nameof(global::Broadcast.CallTargetClearElements);
    private const string RpcClear = nameof(global::Broadcast.CallRpcClearElements);
#else
    private const string TargetAdd = nameof(global::Broadcast.TargetAddElement);
    private const string RpcAdd = nameof(global::Broadcast.RpcAddElement);
    private const string TargetClear = nameof(global::Broadcast.TargetClearElements);
    private const string RpcClear = nameof(global::Broadcast.RpcClearElements);
#endif

    private static bool ShouldIntercept => !PlayerHud.IsSending && PlayerHud.InterceptGameMessages;

    private static PlayerHud FindHud(NetworkConnection connection)
    {
        if (connection == null)
            return null;

        foreach (Player player in Player.List)
        {
            if (player.Connection == connection && !player.IsHost)
                return PlayerHud.Find(player);
        }

        return null;
    }

    /// <summary>
    /// Applies <paramref name="handle"/> to every player's HUD. Returns <see langword="true"/> (run the original
    /// broadcast to everyone) when no HUD took it; otherwise sends it individually to the players whose HUD did not.
    /// </summary>
    private static bool HandleForEveryone(global::Broadcast instance, Func<PlayerHud, bool> handle, Action<global::Broadcast, NetworkConnection> sendNative)
    {
        List<NetworkConnection> native = new();
        bool anyHandled = false;

        foreach (Player player in Player.List)
        {
            if (player.IsHost || player.Connection == null)
                continue;

            PlayerHud hud = PlayerHud.Find(player);
            if (hud != null && handle(hud))
                anyHandled = true;
            else
                native.Add(player.Connection);
        }

        if (!anyHandled)
            return true;

        PlayerHud.SendUnintercepted(() =>
        {
            foreach (NetworkConnection connection in native)
                sendNative(instance, connection);
        });

        return false;
    }

    [HarmonyPatch(typeof(global::Broadcast), TargetAdd)]
    private static class TargetAddElementPatch
    {
        private static bool Prefix(NetworkConnection conn, string data, uint time)
        {
            if (!ShouldIntercept)
                return true;

            try
            {
                PlayerHud hud = FindHud(conn);
                return hud == null || !hud.HandleGameBroadcast(data, time);
            }
            catch (Exception e)
            {
                ConsoleLogger.Error($"[Hud] Failed to process a broadcast: {e}");
                return true;
            }
        }
    }

    [HarmonyPatch(typeof(global::Broadcast), RpcAdd)]
    private static class RpcAddElementPatch
    {
        private static bool Prefix(global::Broadcast __instance, string data, uint time, bool monospaced)
        {
            if (!ShouldIntercept)
                return true;

            try
            {
                return HandleForEveryone(
                    __instance,
                    hud => hud.HandleGameBroadcast(data, time),
#if SERVER_IS_8
                    (broadcast, connection) => broadcast.CallTargetAddElement(connection, data, time, monospaced));
#else
                    (broadcast, connection) => broadcast.TargetAddElement(connection, data, time, monospaced));
#endif
            }
            catch (Exception e)
            {
                ConsoleLogger.Error($"[Hud] Failed to process a broadcast: {e}");
                return true;
            }
        }
    }

    [HarmonyPatch(typeof(global::Broadcast), TargetClear)]
    private static class TargetClearElementsPatch
    {
        private static bool Prefix(NetworkConnection conn)
        {
            if (!ShouldIntercept)
                return true;

            PlayerHud hud = FindHud(conn);
            return hud == null || !hud.HandleGameBroadcastClear();
        }
    }

    [HarmonyPatch(typeof(global::Broadcast), RpcClear)]
    private static class RpcClearElementsPatch
    {
        private static bool Prefix(global::Broadcast __instance)
        {
            if (!ShouldIntercept)
                return true;

            return HandleForEveryone(
                __instance,
                hud => hud.HandleGameBroadcastClear(),
#if SERVER_IS_8
                (broadcast, connection) => broadcast.CallTargetClearElements(connection));
#else
                (broadcast, connection) => broadcast.TargetClearElements(connection));
#endif
        }
    }
}
#pragma warning restore SA1313
#endif
