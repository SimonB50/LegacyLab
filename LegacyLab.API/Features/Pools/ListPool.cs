using System;
using System.Collections.Generic;

#if SERVER_LE_5 || SERVER_LE_7
using System.Collections;
#else
using System.Collections.Concurrent;
#endif

namespace LegacyLab.API.Features.Pools;

/// <summary>
/// Returns pooled <see cref="List{T}"/>
/// </summary>
/// <typeparam name="T">Element type</typeparam>
public sealed class ListPool<T> : IPool<List<T>>
{
    /// <summary>
    /// Gets a shared <see cref="ListPool{T}"/> instance
    /// </summary>
    public static readonly ListPool<T> Shared = new();

#if SERVER_LE_5 || SERVER_LE_7
    private readonly Queue<List<T>> _pool = new();
    private readonly object _lock = new();

    private bool TryDequeue(out List<T> list)
    {
        lock (_lock)
        {
            if (_pool.Count > 0)
            {
                list = _pool.Dequeue();
                return true;
            }
        }

        list = null;
        return false;
    }

    private void Enqueue(List<T> list)
    {
        lock (_lock)
            _pool.Enqueue(list);
    }
#else
    private readonly ConcurrentQueue<List<T>> _pool = new();

    private bool TryDequeue(out List<T> list) => _pool.TryDequeue(out list);

    private void Enqueue(List<T> list) => _pool.Enqueue(list);
#endif

    /// <summary>
    /// Gives a pooled <see cref="List{T}"/>
    /// </summary>
    /// <returns><see cref="List{T}"/> from the pool</returns>
    public List<T> Rent()
    {
        return TryDequeue(out List<T> list) ? list : new List<T>(512);
    }

    /// <summary>
    /// Gives a pooled <see cref="List{T}"/> with provided capacity
    /// </summary>
    /// <param name="capacity">Requested capacity</param>
    /// <returns><see cref="List{T}"/> from the pool</returns>
    public List<T> Rent(int capacity)
    {
        if (TryDequeue(out List<T> list))
        {
            if (list.Capacity < capacity)
                list.Capacity = capacity;
            return list;
        }

        return new List<T>(Math.Max(capacity, 512));
    }

    /// <summary>
    /// Gives a pooled <see cref="List{T}"/> with initial content
    /// </summary>
    /// <param name="enumerable">Initial content</param>
    /// <returns><see cref="List{T}"/> from the pool</returns>
    public List<T> Rent(IEnumerable<T> enumerable)
    {
        if (TryDequeue(out List<T> list))
        {
            list.AddRange(enumerable);
            return list;
        }

        return new List<T>(enumerable);
    }

    /// <summary>
    /// Returns a <see cref="List{T}"/> to the pool
    /// </summary>
    /// <param name="list">Returned <see cref="List{T}"/></param>
    public void Return(List<T> list)
    {
        list.Clear();
        Enqueue(list);
    }
}
