using System;
using System.Collections.Generic;
using System.Text;

using LegacyLab.API.Features.Wrappers;

using UnityEngine;

namespace LegacyLab.API.Features.Hud;

/// <summary>
/// How <see cref="PlayerHud"/> is drawn on the current game version.
/// </summary>
public enum HudMode
{
    /// <summary>
    /// The game version has no suitable on-screen text (v5-v7); nothing is drawn.
    /// </summary>
    None,

    /// <summary>
    /// Drawn in the broadcast area (v8-v9): at most <see cref="PlayerHud.BroadcastMaxLines"/> centered lines,
    /// only basic rich text (b, i, size, color).
    /// </summary>
    Broadcast,

    /// <summary>
    /// Drawn through the hint system (v10+): elements are positioned freely, full TextMeshPro rich text.
    /// </summary>
    Hint,
}

/// <summary>
/// The HUD of one player: every <see cref="HintElement"/> added to it (and to <see cref="Global"/>) is combined into a
/// single message, so plugins can display text side by side without overwriting each other.
/// </summary>
/// <remarks>
/// <para>How the HUD is drawn depends on the game version, see <see cref="Mode"/>:</para>
/// <list type="bullet">
/// <item><see cref="HudMode.Hint"/> (v10+): elements are positioned freely on screen through the hint system.</item>
/// <item><see cref="HudMode.Broadcast"/> (v8-v9): elements are laid out in the broadcast area, which shows at most
/// <see cref="BroadcastMaxLines"/> centered lines. Elements are taken from the top (lowest <see cref="HintElement.Y"/>);
/// elements sharing the same Y are placed on the same line(s) in Left/Center/Right order; other position settings
/// are ignored.</item>
/// <item><see cref="HudMode.None"/> (v5-v7): nothing is drawn; elements can still be managed.</item>
/// </list>
/// <para>
/// Changes are batched and only sent when the combined text changes. Messages sent by the game or other plugins
/// (hints on v10+, broadcasts on v8-v9) are merged into the HUD while it has visible elements and are shown natively
/// otherwise.
/// </para>
/// </remarks>
/// <example>
/// <code>
/// TextHintElement welcome = new("Welcome!") { Id = "MyPlugin.Welcome", Y = 300, FontSize = 30 };
/// player.Hud.Show(welcome, 10f);                 // removed automatically after 10 seconds
/// welcome.Text = "Welcome back!";                 // redraws automatically
///
/// PlayerHud.Global.Add(new DynamicHintElement(p => $"Players: {Server.PlayerCount}", 1f) { Y = 50 });
/// </code>
/// </example>
public sealed partial class PlayerHud : HintContainer
{
    private static readonly Dictionary<Player, PlayerHud> Huds = new();
    private static readonly List<PlayerHud> TickBuffer = new();
    private static readonly List<KeyValuePair<HintElement, string>> RenderBuffer = new();

    private static float _lastTickAt = -1f;

    private bool _isDirty = true;
    private bool _hasDrawnElements;
    private string _lastRendered = string.Empty;
    private string _lastError;
    private Queue<string> _rawSequence;
    private float _rawInterval;
    private float _rawNextAt;
    private float _nextTimedUpdate = float.MaxValue;
    private float _lastSentAt = float.MinValue;
    private string _lastSent;

    private PlayerHud(Player player)
    {
        Player = player;
    }

    /// <summary>
    /// Gets how the HUD is drawn on the current game version.
    /// </summary>
    public static HudMode Mode =>
#if SERVER_GE_10
        HudMode.Hint;
#elif SERVER_GE_8
        HudMode.Broadcast;
#else
        HudMode.None;
#endif

    /// <summary>
    /// Gets a value indicating whether the HUD is drawn at all on the current game version.
    /// </summary>
    public static bool IsSupported => Mode != HudMode.None;

    /// <summary>
    /// Gets elements shown on every player's HUD.
    /// </summary>
    public static GlobalHud Global { get; } = new();

    /// <summary>
    /// Gets or sets the minimum number of seconds between two messages sent to the same player in
    /// <see cref="HudMode.Hint"/>. Defaults to 0.1.
    /// </summary>
    public static float MinUpdateInterval { get; set; } = 0.1f;

    /// <summary>
    /// Gets or sets the number of seconds after which an unchanged HUD is sent again in <see cref="HudMode.Hint"/>, to
    /// recover from anything that overwrote it. Defaults to 10.
    /// </summary>
    public static float KeepAliveInterval { get; set; } = 10f;

    /// <summary>
    /// Gets or sets a value indicating whether messages sent by the game or other plugins (hints on v10+, broadcasts on
    /// v8-v9) are merged into the HUD. Defaults to <see langword="true"/>.
    /// </summary>
    public static bool InterceptGameMessages { get; set; } = true;

    /// <summary>
    /// Gets or sets the Y coordinate of the bottom edge of merged game hints (<see cref="HudMode.Hint"/>).
    /// Defaults to the game's hint position.
    /// </summary>
    public static float GameHintY { get; set; } = 700f;

    /// <summary>
    /// Gets or sets the font size of merged game hints (<see cref="HudMode.Hint"/>). Defaults to the game's hint font size.
    /// </summary>
    public static float GameHintFontSize { get; set; } = 34.7f;

    /// <summary>
    /// Gets or sets the number of lines the broadcast area can show (<see cref="HudMode.Broadcast"/>). Defaults to 3.
    /// </summary>
    public static int BroadcastMaxLines { get; set; } = 3;

    /// <summary>
    /// Gets or sets the number of spaces between Left, Center and Right parts of a broadcast line
    /// (<see cref="HudMode.Broadcast"/>). Defaults to 6.
    /// </summary>
    public static int BroadcastSlotSpacing { get; set; } = 6;

    /// <summary>
    /// Gets or sets the minimum number of seconds between two broadcasts sent to the same player
    /// (<see cref="HudMode.Broadcast"/>). The client logs every broadcast to its console, so keep this high. Defaults to 1.
    /// </summary>
    public static float BroadcastMinUpdateInterval { get; set; } = 1f;

    /// <summary>
    /// Gets the player owning this HUD.
    /// </summary>
    public Player Player { get; }

    /// <summary>
    /// Gets a value indicating whether a message sent by this HUD is being delivered right now. Lets the HUD's own
    /// messages pass through the interception patches.
    /// </summary>
    internal static bool IsSending { get; private set; }

    private static float EffectiveMinInterval =>
        Mode == HudMode.Broadcast ? Math.Max(MinUpdateInterval, BroadcastMinUpdateInterval) : MinUpdateInterval;

    /// <summary>
    /// Gets the HUD of <paramref name="player"/>, creating it on first use.
    /// </summary>
    /// <param name="player">The player.</param>
    /// <returns>The player's HUD.</returns>
    public static PlayerHud Get(Player player)
    {
        if (player == null)
            throw new ArgumentNullException(nameof(player));

        if (!Huds.TryGetValue(player, out PlayerHud hud))
        {
            hud = new PlayerHud(player);
            Huds[player] = hud;
            HudUpdater.Ensure();
        }

        return hud;
    }

    /// <summary>
    /// Gets the text produced by the last render (sent or not). Useful for diagnostics.
    /// </summary>
    public string RenderedText => _lastRendered;

    /// <summary>
    /// Describes the state of this HUD and of the HUD update loop, for diagnostics.
    /// </summary>
    /// <returns>A multi-line report.</returns>
    public string GetDiagnostics()
    {
        float now = HudClock.Now;
        StringBuilder report = new();
        report.Append("Mode: ").Append(Mode)
            .Append("\nUpdate loop: ").Append(_lastTickAt < 0f ? "NEVER RAN (HudUpdater not running)" : $"last tick {now - _lastTickAt:0.00}s ago")
            .Append("\nElements: ").Append(Count).Append(" own, ").Append(Global.Count).Append(" global; drawn in last render: ").Append(_hasDrawnElements)
            .Append("\nPending redraw: ").Append(_isDirty)
            .Append("\nLast sent: ").Append(_lastSent == null ? "nothing (or refresh pending)" : $"{_lastSent.Length} chars, {now - _lastSentAt:0.0}s ago")
            .Append("\nLast error: ").Append(_lastError ?? "-")
            .Append("\nRendered (").Append(_lastRendered.Length).Append(" chars): ")
            .Append(_lastRendered.Length > 300 ? _lastRendered.Substring(0, 300) + "..." : _lastRendered);
        return report.ToString();
    }

    /// <summary>
    /// Shows raw texts one after another (see <see cref="ShowRaw"/>), each for <paramref name="interval"/> seconds,
    /// pausing the HUD meanwhile. Intended for diagnostics, e.g. to find which rich-text tags a client displays.
    /// </summary>
    /// <param name="texts">The texts to show, in order.</param>
    /// <param name="interval">Seconds each text stays on screen.</param>
    public void ShowRawSequence(IEnumerable<string> texts, float interval)
    {
        _rawSequence = new Queue<string>(texts);
        _rawInterval = Math.Max(0.5f, interval);
        _rawNextAt = 0f;
        HudUpdater.Ensure();
    }

    /// <summary>
    /// Schedules a redraw, bypassing the "unchanged text" check.
    /// </summary>
    public void Refresh()
    {
        _lastSent = null;
        _isDirty = true;
    }

    /// <inheritdoc />
    internal override void OnChanged() => _isDirty = true;

    /// <summary>
    /// Gets the HUD of a player without creating it.
    /// </summary>
    /// <param name="player">The player.</param>
    /// <returns>The HUD, or <see langword="null"/> if the player has none yet.</returns>
    internal static PlayerHud Find(Player player) =>
        player != null && Huds.TryGetValue(player, out PlayerHud hud) ? hud : null;

    /// <summary>
    /// Marks every HUD dirty. Called when <see cref="Global"/> changes.
    /// </summary>
    internal static void MarkAllDirty()
    {
        foreach (PlayerHud hud in Huds.Values)
            hud._isDirty = true;
    }

    /// <summary>
    /// Forgets the HUD of a player who left.
    /// </summary>
    /// <param name="player">The player.</param>
    internal static void Destroy(Player player)
    {
        if (player != null && Huds.TryGetValue(player, out PlayerHud hud))
        {
            hud.Clear();
            Huds.Remove(player);
        }
    }

    /// <summary>
    /// Forgets every HUD. Called when the round restarts and all players are recreated.
    /// </summary>
    internal static void Reset()
    {
        foreach (PlayerHud hud in Huds.Values)
            hud.Clear();

        Huds.Clear();
    }

    /// <summary>
    /// Updates and, if needed, sends every HUD.
    /// </summary>
    /// <param name="now">The current <see cref="HudClock.Now"/>.</param>
    internal static void TickAll(float now)
    {
        _lastTickAt = now;
        Global.RemoveExpired(now);

        // Global elements must reach players who never touched their HUD.
        if (Global.Count > 0)
        {
            foreach (Player player in Player.List)
            {
                if (!player.IsHost)
                    Get(player);
            }
        }

        TickBuffer.Clear();
        TickBuffer.AddRange(Huds.Values);
        foreach (PlayerHud hud in TickBuffer)
            hud.Tick(now);
    }

    private void Tick(float now)
    {
        RemoveExpired(now);

        if (TickRawSequence(now))
            return;

        if (!BeforeRender(now))
            return;

        bool keepAlive = !string.IsNullOrEmpty(_lastSent) && now - _lastSentAt >= BackendKeepAliveInterval;
        if (!_isDirty && !keepAlive && now < _nextTimedUpdate)
            return;

        if (now - _lastSentAt < EffectiveMinInterval)
            return;

        _isDirty = false;

        float minInterval = float.MaxValue;
        RenderBuffer.Clear();
        int drawn = Collect(Elements, ref minInterval) + Collect(Global.Elements, ref minInterval);
        _hasDrawnElements = drawn > 0;
        _nextTimedUpdate = minInterval == float.MaxValue ? float.MaxValue : now + Math.Max(minInterval, EffectiveMinInterval);

        string content = RenderContent(now, drawn);
        _lastRendered = content;

        if (content == _lastSent && !keepAlive)
            return;

        // Nothing to show and nothing shown: no need to clear the screen.
        if (content.Length == 0 && string.IsNullOrEmpty(_lastSent))
        {
            _lastSent = content;
            return;
        }

        if (!SendContent(content))
        {
            _lastError ??= "sending failed";
            return;
        }

        _lastSent = content;
        _lastSentAt = now;
    }

    /// <summary>
    /// Advances a <see cref="ShowRawSequence"/> run.
    /// </summary>
    /// <returns><see langword="true"/> while the sequence runs (the HUD must not draw).</returns>
    private bool TickRawSequence(float now)
    {
        if (_rawSequence == null)
            return false;

        if (now < _rawNextAt)
            return true;

        if (_rawSequence.Count == 0)
        {
            _rawSequence = null;
            Refresh();
            return false;
        }

        ShowRaw(_rawSequence.Dequeue(), _rawInterval + 0.5f);
        _rawNextAt = now + _rawInterval;
        return true;
    }

    private int Collect(IList<HintElement> elements, ref float minInterval)
    {
        int drawn = 0;

        foreach (HintElement element in elements)
        {
            if (!element.IsVisible)
                continue;

            if (element.UpdateInterval > 0f && element.UpdateInterval < minInterval)
                minInterval = element.UpdateInterval;

            string text;
            try
            {
                text = element.GetText(Player);
            }
            catch (Exception e)
            {
                ConsoleLogger.Error($"[Hud] Element '{element.Id ?? element.GetType().Name}' failed to produce text: {e}");
                continue;
            }

            if (string.IsNullOrEmpty(text))
                continue;

            RenderBuffer.Add(new KeyValuePair<HintElement, string>(element, text));
            drawn++;
        }

        return drawn;
    }

    /// <summary>
    /// Runs <paramref name="send"/> with <see cref="IsSending"/> set, so interception patches let it through.
    /// </summary>
    internal static void SendUnintercepted(Action send)
    {
        IsSending = true;
        try
        {
            send();
        }
        finally
        {
            IsSending = false;
        }
    }
}

#if SERVER_LE_7
/// <summary>
/// <see cref="HudMode.None"/> backend (v5-v7): the game has no per-player on-screen text, so nothing is drawn.
/// </summary>
public sealed partial class PlayerHud
{
    private float BackendKeepAliveInterval => float.MaxValue;

    private bool BeforeRender(float now) => false;

    private string RenderContent(float now, int drawn) => string.Empty;

    private bool SendContent(string content) => false;

    /// <summary>
    /// Does nothing: the game version has no per-player on-screen text.
    /// </summary>
    /// <param name="text">The text.</param>
    /// <param name="duration">The duration in seconds.</param>
    /// <returns>Always <see langword="false"/>.</returns>
    public bool ShowRaw(string text, float duration) => false;
}
#endif

/// <summary>
/// The time source used by the HUD for durations and refresh intervals.
/// </summary>
internal static class HudClock
{
    /// <summary>
    /// Gets the current time in seconds. Unaffected by time scale and scene reloads.
    /// </summary>
    public static float Now => Time.realtimeSinceStartup;
}

/// <summary>
/// Drives every <see cref="PlayerHud"/> once per frame. Lives on a hidden object that survives scene reloads.
/// </summary>
internal sealed class HudUpdater : MonoBehaviour
{
    private static HudUpdater _instance;

    /// <summary>
    /// Creates the updater object if it does not exist yet (or was destroyed).
    /// </summary>
    public static void Ensure()
    {
        if (_instance != null)
            return;

        GameObject host = new("LegacyLab.HudUpdater");
        DontDestroyOnLoad(host);
        _instance = host.AddComponent<HudUpdater>();

        if (_instance == null)
            ConsoleLogger.Error("[Hud] Could not add the HUD updater component; the HUD will not be drawn.");
    }

    private void Start() => ConsoleLogger.Info("[Hud] HUD update loop started.");

    private void Update()
    {
        try
        {
            PlayerHud.TickAll(HudClock.Now);
        }
        catch (Exception e)
        {
            ConsoleLogger.Error($"[Hud] Update failed: {e}");
        }
    }
}
