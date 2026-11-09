using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace LegacyLab.API.Features.Hud;

/// <summary>
/// A set of <see cref="HintElement"/>s, optionally with an expiry time per element.
/// Base of <see cref="PlayerHud"/> (one player) and <see cref="GlobalHud"/> (every player).
/// </summary>
public abstract class HintContainer
{
    private readonly List<HintElement> _elements = new();
    private readonly Dictionary<HintElement, float> _expiry = new();

    /// <summary>
    /// Initializes a new instance of the <see cref="HintContainer"/> class.
    /// </summary>
    internal HintContainer()
    {
        Elements = _elements.AsReadOnly();
    }

    /// <summary>
    /// Gets the elements in this container, in insertion order.
    /// </summary>
    public ReadOnlyCollection<HintElement> Elements { get; }

    /// <summary>
    /// Gets the number of elements in this container.
    /// </summary>
    public int Count => _elements.Count;

    /// <summary>
    /// Adds an element until it is removed. If another element with the same <see cref="HintElement.Id"/> is present,
    /// it is replaced. Adding an element that is already present cancels its expiry.
    /// </summary>
    /// <param name="element">The element to add.</param>
    public void Add(HintElement element) => AddInternal(element, null);

    /// <summary>
    /// Adds an element for <paramref name="duration"/> seconds. Showing an element that is already present restarts
    /// its timer.
    /// </summary>
    /// <param name="element">The element to show.</param>
    /// <param name="duration">How long the element stays, in seconds.</param>
    public void Show(HintElement element, float duration) => AddInternal(element, HudClock.Now + duration);

    /// <summary>
    /// Removes an element.
    /// </summary>
    /// <param name="element">The element to remove.</param>
    /// <returns><see langword="true"/> if the element was present.</returns>
    public bool Remove(HintElement element)
    {
        if (element == null || !_elements.Remove(element))
            return false;

        _expiry.Remove(element);
        element.RemoveOwner(this);
        OnChanged();
        return true;
    }

    /// <summary>
    /// Removes the element with the given <see cref="HintElement.Id"/>.
    /// </summary>
    /// <param name="id">The element id.</param>
    /// <returns><see langword="true"/> if an element was removed.</returns>
    public bool Remove(string id) => Remove(Get(id));

    /// <summary>
    /// Gets the element with the given <see cref="HintElement.Id"/>.
    /// </summary>
    /// <param name="id">The element id.</param>
    /// <returns>The element, or <see langword="null"/> if none has that id.</returns>
    public HintElement Get(string id)
    {
        if (string.IsNullOrEmpty(id))
            return null;

        foreach (HintElement element in _elements)
        {
            if (element.Id == id)
                return element;
        }

        return null;
    }

    /// <summary>
    /// Gets the element with the given <see cref="HintElement.Id"/> as <typeparamref name="T"/>.
    /// </summary>
    /// <typeparam name="T">The expected element type.</typeparam>
    /// <param name="id">The element id.</param>
    /// <param name="element">The element, if found.</param>
    /// <returns><see langword="true"/> if an element of type <typeparamref name="T"/> has that id.</returns>
    public bool TryGet<T>(string id, out T element)
        where T : HintElement
    {
        element = Get(id) as T;
        return element != null;
    }

    /// <summary>
    /// Determines whether the container holds <paramref name="element"/>.
    /// </summary>
    /// <param name="element">The element.</param>
    /// <returns><see langword="true"/> if the element is present.</returns>
    public bool Contains(HintElement element) => element != null && _elements.Contains(element);

    /// <summary>
    /// Removes every element.
    /// </summary>
    public void Clear()
    {
        if (_elements.Count == 0)
            return;

        foreach (HintElement element in _elements)
            element.RemoveOwner(this);

        _elements.Clear();
        _expiry.Clear();
        OnChanged();
    }

    /// <summary>
    /// Called when the set of elements or one of the elements changes.
    /// </summary>
    internal abstract void OnChanged();

    /// <summary>
    /// Removes elements whose duration has passed.
    /// </summary>
    /// <param name="now">The current <see cref="HudClock.Now"/>.</param>
    internal void RemoveExpired(float now)
    {
        if (_expiry.Count == 0)
            return;

        List<HintElement> expired = null;
        foreach (KeyValuePair<HintElement, float> entry in _expiry)
        {
            if (entry.Value <= now)
                (expired ??= new List<HintElement>()).Add(entry.Key);
        }

        if (expired == null)
            return;

        foreach (HintElement element in expired)
            Remove(element);
    }

    private void AddInternal(HintElement element, float? expiresAt)
    {
        if (element == null)
            return;

        if (!_elements.Contains(element))
        {
            HintElement sameId = Get(element.Id);
            if (sameId != null)
                Remove(sameId);

            _elements.Add(element);
            element.AddOwner(this);
        }

        if (expiresAt.HasValue)
            _expiry[element] = expiresAt.Value;
        else
            _expiry.Remove(element);

        OnChanged();
    }
}

/// <summary>
/// Elements shown on every player's HUD, including players who join later. Access it through
/// <see cref="PlayerHud.Global"/>. Use a <see cref="DynamicHintElement"/> to vary the text per player, or return
/// <see langword="null"/> from it to hide the element for some players.
/// </summary>
public sealed class GlobalHud : HintContainer
{
    /// <summary>
    /// Initializes a new instance of the <see cref="GlobalHud"/> class.
    /// </summary>
    internal GlobalHud()
    {
    }

    /// <inheritdoc />
    internal override void OnChanged()
    {
        PlayerHud.MarkAllDirty();

        if (Count > 0)
            HudUpdater.Ensure();
    }
}
