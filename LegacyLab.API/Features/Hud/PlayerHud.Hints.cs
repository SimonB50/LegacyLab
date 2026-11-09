#if SERVER_GE_10
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

using HarmonyLib;

using Hints;

using LegacyLab.API.Features.Wrappers;

namespace LegacyLab.API.Features.Hud;

/// <summary>
/// <see cref="HudMode.Hint"/> backend (v10+): the HUD is one long-lived hint, positioned with TextMeshPro tags.
/// </summary>
public sealed partial class PlayerHud
{
    private const float NativeHintDuration = 99999f;
    private const int MaxHintBytes = 32000;

    private readonly TextHintElement _gameHint = new()
    {
        Id = "LegacyLab.GameHint",
        VerticalAlign = HintVerticalAlign.Bottom,
    };

    private bool _gameHintIntercepted;
    private float _aspectRatio = 16f / 9f;
    private float _gameHintExpiresAt;
    private float _pausedUntil;
    private bool _oversizeReported;

    /// <summary>
    /// Gets a value indicating whether a game hint is currently merged into this HUD.
    /// </summary>
    public bool HasGameHint => _gameHintExpiresAt > HudClock.Now;

    private float BackendKeepAliveInterval => KeepAliveInterval;

    /// <summary>
    /// Handles a text hint sent through <c>HintDisplay.Show</c> by the game or another plugin.
    /// </summary>
    /// <param name="text">The formatted hint text.</param>
    /// <param name="duration">The hint duration in seconds.</param>
    /// <returns><see langword="true"/> if the HUD shows the hint itself and the original must be skipped.</returns>
    internal bool HandleGameTextHint(string text, float duration)
    {
        _gameHint.Text = text;
        _gameHintExpiresAt = HudClock.Now + duration;
        _gameHintIntercepted = _hasDrawnElements;

        if (!_gameHintIntercepted)
        {
            // Nothing of ours on screen: let the game show it natively. If elements appear before it expires,
            // the next render redraws it as part of the HUD.
            _lastSent = null;
            return false;
        }

        _isDirty = true;
        return true;
    }

    /// <summary>
    /// Handles a non-text hint (e.g. a translated game hint) that cannot be merged: the HUD stays hidden behind it
    /// until it expires.
    /// </summary>
    /// <param name="duration">The hint duration in seconds.</param>
    internal void HandleUnmergeableHint(float duration)
    {
        _pausedUntil = Math.Max(_pausedUntil, HudClock.Now + duration);
        _lastSent = null;
    }

    private bool BeforeRender(float now)
    {
        // Left/right elements follow the screen edges, which depend on the player's aspect ratio.
        float aspectRatio = Player.AspectRatio;
        if (Math.Abs(aspectRatio - _aspectRatio) > 0.001f)
        {
            _aspectRatio = aspectRatio;
            _isDirty = true;
        }

        if (_gameHintExpiresAt != 0f && _gameHintExpiresAt <= now)
        {
            _gameHintExpiresAt = 0f;
            _gameHintIntercepted = false;
            _isDirty = true;
        }

        if (_pausedUntil != 0f)
        {
            if (now < _pausedUntil)
                return false;

            _pausedUntil = 0f;
            _isDirty = true;
        }

        return true;
    }

    private string RenderContent(float now, int drawn)
    {
        // A game hint is redrawn by the HUD next to our own elements (or when it was intercepted); otherwise the
        // game shows it natively.
        if ((drawn > 0 || _gameHintIntercepted) && _gameHintExpiresAt > now)
        {
            _gameHint.Y = GameHintY;
            _gameHint.FontSize = GameHintFontSize;
            RenderBuffer.Add(new KeyValuePair<HintElement, string>(_gameHint, _gameHint.Text));
        }

        return HudRenderer.Render(RenderBuffer, HudRenderer.GetScreenEdgeOffset(_aspectRatio));
    }

    /// <summary>
    /// Sends <paramref name="text"/> to the player as a hint, bypassing the HUD (it is replaced by the next HUD
    /// update). Intended for diagnostics, e.g. to check whether a given text or duration is displayed by the client.
    /// </summary>
    /// <param name="text">The raw hint text (TextMeshPro rich text).</param>
    /// <param name="duration">The duration in seconds.</param>
    /// <returns><see langword="true"/> if the hint was sent.</returns>
    public bool ShowRaw(string text, float duration) => SendHint(text, duration);

    private bool SendContent(string content)
    {
        if (Encoding.UTF8.GetByteCount(content) > MaxHintBytes)
        {
            if (!_oversizeReported)
            {
                ConsoleLogger.Warn($"[Hud] HUD of {Player.Nickname} exceeds {MaxHintBytes} bytes and was not sent. Reduce the number or size of elements.");
                _oversizeReported = true;
            }

            _lastError = $"content exceeds {MaxHintBytes} bytes";
            return false;
        }

        _oversizeReported = false;

        // An empty message would be ignored by the client; a short blank hint clears the screen instead.
        return content.Length == 0 ? SendHint(" ", 0.1f) : SendHint(content, NativeHintDuration);
    }

    private bool SendHint(string text, float duration)
    {
        if (Player.GameObject == null || Player.IsHost)
        {
            _lastError = "player has no game object or is the host";
            return false;
        }

#if SERVER_IS_10
        HintDisplay display = Player.GameObject.GetComponent<HintDisplay>();
#else
        HintDisplay display = Player.ReferenceHub?.hints;
#endif
        if (display == null)
        {
            _lastError = "player has no HintDisplay";
            return false;
        }

        // The game always sends effects with its hints; a constant full alpha keeps the HUD visible for its whole
        // (very long) duration, unlike the fade presets, whose timings scale with the duration.
        TextHint hint = new(
            text,
            new HintParameter[] { new StringHintParameter(string.Empty) },
            new HintEffect[] { new AlphaEffect(1f) },
            duration);

        try
        {
            SendUnintercepted(() => display.Show(hint));
        }
        catch (Exception e)
        {
            _lastError = $"HintDisplay.Show threw: {e.Message}";
            ConsoleLogger.Error($"[Hud] Failed to send the HUD of {Player.Nickname}: {e}");
            return false;
        }

        _lastError = null;
        return true;
    }
}

/// <summary>
/// Combines positioned elements into the single rich-text string sent as the player's hint.
/// </summary>
/// <remarks>
/// Every line is placed absolutely: a near-zero <c>&lt;line-height&gt;</c> stops lines from pushing each other, and
/// <c>&lt;voffset&gt;</c> moves each line to its Y coordinate (<c>voffset = Baseline - lineBottom</c>). The placeholders
/// at the start and end pin the extents of the text block, so the block - and therefore every element - stays in place
/// regardless of which other elements are visible.
/// <para>
/// The game's TextMeshPro (v10-v13) rejects <c>line-height=0</c> (a zero value is treated as invalid and the tag is
/// printed literally), rejects <c>-9999</c> (its parse-error sentinel) and drops the whole hint for huge offsets such
/// as 9999, so the values below stay clear of those.
/// </para>
/// </remarks>
internal static class HudRenderer
{
    /// <summary>
    /// The Y coordinate whose voffset is 0, i.e. where the game draws an unmodified hint line.
    /// </summary>
    public const float Baseline = 700f;

    /// <summary>
    /// A line height small enough to act as zero while still being accepted by the game's TextMeshPro.
    /// </summary>
    private const string ZeroLineHeight = "<line-height=0.001>";

    /// <summary>
    /// The width of the game's hint area in virtual pixels (measured on a 1080p screen).
    /// </summary>
    public const float HintAreaWidth = 1200f;

    /// <summary>
    /// A fully transparent character that ends right-aligned lines, so a preceding <c>&lt;space&gt;</c> counts towards
    /// the line width.
    /// </summary>
    private const string InvisibleLineEnd = "<color=#00000000>.</color>";

    private const string PlaceholderTop = ZeroLineHeight + "<voffset=1000>P</voffset>";
    private const string PlaceholderBottom = ZeroLineHeight + "<voffset=-1000>P</voffset>";

    private static readonly StringBuilder Builder = new();
    private static readonly List<RenderItem> Items = new();

    private static float _screenEdgeOffset;

    /// <summary>
    /// Gets the distance between two lines of the given font size, measured from the game's hint font.
    /// </summary>
    /// <param name="fontSize">The font size.</param>
    /// <returns>The line height in virtual pixels.</returns>
    public static float GetLineHeight(float fontSize) => (1.117129f * fontSize) + 1.13576f;

    /// <summary>
    /// Gets the distance between the edge of the hint area and the edge of the screen, in virtual pixels. The hint
    /// area is <see cref="HintAreaWidth"/> wide and centered, and the screen is <c>aspectRatio * 1080</c> wide.
    /// </summary>
    /// <param name="aspectRatio">The player's screen aspect ratio (width / height).</param>
    /// <returns>The distance (0 when the screen is not wider than the hint area).</returns>
    public static float GetScreenEdgeOffset(float aspectRatio)
    {
        float offset = ((aspectRatio * 1080f) - HintAreaWidth) / 2f;
        return offset < 0f ? 0f : Math.Min(offset, HintAreaWidth);
    }

    /// <summary>
    /// Builds the hint text for the given elements.
    /// </summary>
    /// <param name="elements">Element and resolved text pairs. Entries with empty text are skipped.</param>
    /// <param name="screenEdgeOffset">The player's <see cref="GetScreenEdgeOffset"/>, used to put left/right aligned
    /// elements at the screen edges.</param>
    /// <returns>The combined hint text, or an empty string if nothing is visible.</returns>
    public static string Render(IEnumerable<KeyValuePair<HintElement, string>> elements, float screenEdgeOffset)
    {
        _screenEdgeOffset = screenEdgeOffset;

        Items.Clear();
        foreach (KeyValuePair<HintElement, string> entry in elements)
        {
            if (string.IsNullOrEmpty(entry.Value))
                continue;

            string[] lines = entry.Value.Replace("\r\n", "\n").Split('\n');
            float lineHeight = GetLineHeight(entry.Key.FontSize) * entry.Key.LineSpacing;
            float height = lines.Length * lineHeight;
            float top = entry.Key.VerticalAlign switch
            {
                HintVerticalAlign.Middle => entry.Key.Y - (height / 2f),
                HintVerticalAlign.Bottom => entry.Key.Y - height,
                _ => entry.Key.Y,
            };

            Items.Add(new RenderItem(entry.Key, lines, top, lineHeight));
        }

        if (Items.Count == 0)
            return string.Empty;

        // Draw from top to bottom so overlapping elements layer predictably (later = on top).
        Items.Sort((a, b) => a.Top.CompareTo(b.Top));

        Builder.Length = 0;
        Builder.Append(PlaceholderTop);

        foreach (RenderItem item in Items)
            AppendItem(item);

        Builder.Append(PlaceholderBottom);

        // The client runs string.Format on hint text when parameters are present (they always are, see PlayerHud.Send).
        return Builder.Replace("{", "{{").Replace("}", "}}").ToString();
    }

    private static void AppendItem(RenderItem item)
    {
        HintElement element = item.Element;

        Builder.Append("<size=").Append(Format(element.FontSize)).Append('>');

        // Left/right elements are moved from the edge of the centered hint area to the edge of the screen; X is then the
        // distance from the screen edge. The game's TextMeshPro ignores negative margins, so:
        //  - left: a <pos> before each line (negative positions are honored),
        //  - right: a <space> after each line followed by an invisible character - trailing whitespace (including
        //    <space>) is excluded from the line width used for right alignment, a visible character is not.
        // Zero values are skipped (treated as invalid by the game's TextMeshPro, see ZeroLineHeight).
        HintAlignment alignment = element.Alignment;
        float shift = alignment == HintAlignment.Center ? element.X : element.X - _screenEdgeOffset;
        bool hasShift = Math.Abs(shift) > 0.001f;

        if (alignment == HintAlignment.Left)
            Builder.Append("<align=left>");
        else if (alignment == HintAlignment.Right)
            Builder.Append("<align=right>");

        for (int i = 0; i < item.Lines.Length; i++)
        {
            string line = item.Lines[i];
            if (line.Length == 0)
                continue;

            float lineBottom = item.Top + ((i + 1) * item.LineHeight);

            if (hasShift && alignment != HintAlignment.Right)
                Builder.Append("<pos=").Append(Format(shift)).Append('>');

            Builder.Append(ZeroLineHeight).Append("<voffset=").Append(Format(Baseline - lineBottom)).Append('>')
                .Append(line);

            if (hasShift && alignment == HintAlignment.Right)
                Builder.Append("<space=").Append(Format(shift)).Append('>').Append(InvisibleLineEnd);

            Builder.Append('\n')
                .Append("</voffset>");
        }

        if (alignment != HintAlignment.Center)
            Builder.Append("</align>");

        Builder.Append("</size>");
    }

    private static string Format(float value) => value.ToString("0.###", CultureInfo.InvariantCulture);

    private readonly struct RenderItem
    {
        public RenderItem(HintElement element, string[] lines, float top, float lineHeight)
        {
            Element = element;
            Lines = lines;
            Top = top;
            LineHeight = lineHeight;
        }

        public HintElement Element { get; }

        public string[] Lines { get; }

        public float Top { get; }

        public float LineHeight { get; }
    }
}

#pragma warning disable SA1313 // Harmony injects arguments by name (__instance).
/// <summary>
/// Routes hints sent through <see cref="HintDisplay.Show"/> (by the game, other plugins or <see cref="Player.ShowHint"/>)
/// into the player's <see cref="PlayerHud"/>, so they do not erase the HUD and the HUD does not erase them.
/// </summary>
[HarmonyPatch(typeof(HintDisplay), nameof(HintDisplay.Show))]
internal static class GameHintPatch
{
    private static bool Prefix(HintDisplay __instance, Hint hint)
    {
        if (PlayerHud.IsSending || !PlayerHud.InterceptGameMessages || hint == null || __instance == null)
            return true;

        Player player = Player.Get(__instance.gameObject);
        if (player == null || player.IsHost)
            return true;

        try
        {
            PlayerHud hud = PlayerHud.Get(player);

            if (hint is TextHint textHint && TryFormat(textHint, out string text))
                return !hud.HandleGameTextHint(text, hint.DurationScalar);

            hud.HandleUnmergeableHint(hint.DurationScalar);
        }
        catch (Exception e)
        {
            ConsoleLogger.Error($"[Hud] Failed to process a game hint: {e}");
        }

        return true;
    }

    /// <summary>
    /// Produces the text the client would display: the client formats the text with its parameters, which can only be
    /// reproduced here for string parameters.
    /// </summary>
    private static bool TryFormat(TextHint hint, out string text)
    {
        text = hint.Text ?? string.Empty;
        HintParameter[] parameters = hint.Parameters;

        if (parameters == null || parameters.Length == 0)
            return true;

        object[] values = new object[parameters.Length];
        for (int i = 0; i < parameters.Length; i++)
        {
            if (parameters[i] is not StringHintParameter stringParameter)
                return false;

            values[i] = stringParameter.Value;
        }

        try
        {
            text = string.Format(CultureInfo.InvariantCulture, text, values);
            return true;
        }
        catch (FormatException)
        {
            return false;
        }
    }
}
#pragma warning restore SA1313
#endif
