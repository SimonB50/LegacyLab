using System;
using System.Collections.Generic;

using LegacyLab.API.Features.Wrappers;

namespace LegacyLab.API.Features.Hud;

/// <summary>
/// Horizontal alignment of a <see cref="HintElement"/>.
/// </summary>
public enum HintAlignment
{
    /// <summary>
    /// Text is aligned to the left edge of the hint area.
    /// </summary>
    Left,

    /// <summary>
    /// Text is centered.
    /// </summary>
    Center,

    /// <summary>
    /// Text is aligned to the right edge of the hint area.
    /// </summary>
    Right,
}

/// <summary>
/// Which edge of a <see cref="HintElement"/> is placed at its <see cref="HintElement.Y"/> coordinate.
/// </summary>
public enum HintVerticalAlign
{
    /// <summary>
    /// <see cref="HintElement.Y"/> is the top edge; lines extend downwards.
    /// </summary>
    Top,

    /// <summary>
    /// <see cref="HintElement.Y"/> is the vertical center.
    /// </summary>
    Middle,

    /// <summary>
    /// <see cref="HintElement.Y"/> is the bottom edge; lines extend upwards.
    /// </summary>
    Bottom,
}

/// <summary>
/// A positioned piece of text on a player's HUD. Many elements (from many plugins) are combined into the single hint
/// the game can display at a time.
/// </summary>
/// <remarks>
/// <para>
/// Coordinates use a virtual screen: <see cref="Y"/> goes from <c>0</c> (top) to <c>1080</c> (bottom), roughly pixels on a 1080p screen; the
/// game's default hint position is around <c>700</c>. <see cref="Alignment"/> <see cref="HintAlignment.Left"/> and
/// <see cref="HintAlignment.Right"/> put the element at that screen edge (following each player's aspect ratio) and
/// <see cref="X"/> is the distance from that edge; for <see cref="HintAlignment.Center"/>, <see cref="X"/> shifts the
/// element horizontally.
/// </para>
/// <para>
/// Changing any property schedules a redraw of every HUD showing the element. One element instance may be shown on
/// several HUDs (e.g. through <see cref="PlayerHud.Global"/>); its text is resolved per player.
/// </para>
/// </remarks>
public abstract class HintElement
{
    /// <summary>
    /// The default font size of elements.
    /// </summary>
    public const float DefaultFontSize = 20f;

    private readonly List<HintContainer> _owners = new();

    private string _id;
    private float _x;
    private float _y = 700f;
    private float _fontSize = DefaultFontSize;
    private float _lineSpacing = 1f;
    private HintAlignment _alignment = HintAlignment.Center;
    private HintVerticalAlign _verticalAlign = HintVerticalAlign.Top;
    private bool _isVisible = true;

    /// <summary>
    /// Gets or sets an optional identifier. Adding an element to a container that already holds another element with
    /// the same id replaces that element. Prefix ids with your plugin name to avoid collisions.
    /// </summary>
    public string Id
    {
        get => _id;
        set => _id = value;
    }

    /// <summary>
    /// Gets or sets the horizontal offset in virtual pixels: the distance from the screen edge for left/right aligned
    /// elements, or a shift from the center for centered ones.
    /// </summary>
    public float X
    {
        get => _x;
        set => Set(ref _x, value);
    }

    /// <summary>
    /// Gets or sets the vertical position in virtual pixels (0 = top, 1080 = bottom).
    /// </summary>
    public float Y
    {
        get => _y;
        set => Set(ref _y, value);
    }

    /// <summary>
    /// Gets or sets the font size. Defaults to <see cref="DefaultFontSize"/>.
    /// </summary>
    public float FontSize
    {
        get => _fontSize;
        set => Set(ref _fontSize, value);
    }

    /// <summary>
    /// Gets or sets a multiplier for the distance between lines of this element. Defaults to <c>1</c>.
    /// </summary>
    public float LineSpacing
    {
        get => _lineSpacing;
        set => Set(ref _lineSpacing, value);
    }

    /// <summary>
    /// Gets or sets the horizontal alignment. Defaults to <see cref="HintAlignment.Center"/>.
    /// </summary>
    public HintAlignment Alignment
    {
        get => _alignment;
        set => Set(ref _alignment, value);
    }

    /// <summary>
    /// Gets or sets which edge of the element is placed at <see cref="Y"/>. Defaults to <see cref="HintVerticalAlign.Top"/>.
    /// </summary>
    public HintVerticalAlign VerticalAlign
    {
        get => _verticalAlign;
        set => Set(ref _verticalAlign, value);
    }

    /// <summary>
    /// Gets or sets a value indicating whether the element is drawn. Hidden elements stay in their containers.
    /// </summary>
    public bool IsVisible
    {
        get => _isVisible;
        set => Set(ref _isVisible, value);
    }

    /// <summary>
    /// Gets the interval in seconds after which the text should be resolved again, or <c>0</c> if it only changes
    /// when <see cref="Invalidate"/> is called.
    /// </summary>
    public virtual float UpdateInterval => 0f;

    /// <summary>
    /// Resolves the text shown to <paramref name="player"/>. Return <see langword="null"/> or an empty string to
    /// hide the element for that player. Lines are separated with <c>\n</c>; TMP rich text tags are supported but
    /// should be closed within the element.
    /// </summary>
    /// <param name="player">The player whose HUD is being drawn.</param>
    /// <returns>The text to draw.</returns>
    public abstract string GetText(Player player);

    /// <summary>
    /// Schedules a redraw of every HUD showing this element.
    /// </summary>
    public void Invalidate()
    {
        for (int i = 0; i < _owners.Count; i++)
            _owners[i].OnChanged();
    }

    /// <summary>
    /// Assigns <paramref name="value"/> to <paramref name="field"/> and calls <see cref="Invalidate"/> if it changed.
    /// </summary>
    /// <typeparam name="T">The field type.</typeparam>
    /// <param name="field">The backing field.</param>
    /// <param name="value">The new value.</param>
    protected void Set<T>(ref T field, T value)
    {
        if (EqualityComparer<T>.Default.Equals(field, value))
            return;

        field = value;
        Invalidate();
    }

    /// <summary>
    /// Registers a container that displays this element.
    /// </summary>
    internal void AddOwner(HintContainer container)
    {
        if (!_owners.Contains(container))
            _owners.Add(container);
    }

    /// <summary>
    /// Unregisters a container that no longer displays this element.
    /// </summary>
    internal void RemoveOwner(HintContainer container) => _owners.Remove(container);
}

/// <summary>
/// A <see cref="HintElement"/> showing the same text to every player. Setting <see cref="Text"/> redraws it.
/// </summary>
public class TextHintElement : HintElement
{
    private string _text;

    /// <summary>
    /// Initializes a new instance of the <see cref="TextHintElement"/> class.
    /// </summary>
    /// <param name="text">The text to show.</param>
    public TextHintElement(string text = null)
    {
        _text = text;
    }

    /// <summary>
    /// Gets or sets the displayed text. Use <c>\n</c> for line breaks.
    /// </summary>
    public string Text
    {
        get => _text;
        set => Set(ref _text, value);
    }

    /// <inheritdoc />
    public override string GetText(Player player) => _text;
}

/// <summary>
/// A <see cref="HintElement"/> whose text is produced per player by a callback and refreshed periodically.
/// </summary>
/// <example>
/// <code>
/// player.Hud.Add(new DynamicHintElement(p => $"HP: {p.Health:0}", updateInterval: 0.5f) { Y = 950, FontSize = 25 });
/// </code>
/// </example>
public class DynamicHintElement : HintElement
{
    private Func<Player, string> _textProvider;
    private float _updateInterval;

    /// <summary>
    /// Initializes a new instance of the <see cref="DynamicHintElement"/> class.
    /// </summary>
    /// <param name="textProvider">Produces the text for a player. Return <see langword="null"/> to hide the element.</param>
    /// <param name="updateInterval">Seconds between refreshes. Values below <see cref="PlayerHud.MinUpdateInterval"/> are clamped.</param>
    public DynamicHintElement(Func<Player, string> textProvider, float updateInterval = 1f)
    {
        _textProvider = textProvider ?? throw new ArgumentNullException(nameof(textProvider));
        _updateInterval = updateInterval;
    }

    /// <summary>
    /// Gets or sets the callback producing the text for a player.
    /// </summary>
    public Func<Player, string> TextProvider
    {
        get => _textProvider;
        set => Set(ref _textProvider, value ?? throw new ArgumentNullException(nameof(value)));
    }

    /// <summary>
    /// Gets the number of seconds between refreshes. Change it with <see cref="SetUpdateInterval"/>.
    /// </summary>
    public override float UpdateInterval => _updateInterval;

    /// <summary>
    /// Sets the number of seconds between refreshes.
    /// </summary>
    /// <param name="seconds">The new interval.</param>
    public void SetUpdateInterval(float seconds) => Set(ref _updateInterval, seconds);

    /// <inheritdoc />
    public override string GetText(Player player) => _textProvider(player);
}
