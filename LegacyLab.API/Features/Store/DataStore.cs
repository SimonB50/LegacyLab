using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

#if SERVER_LE_5 || SERVER_GE_7
using System.Threading;
#else
using System.Threading.Tasks;
#endif

using LegacyLab.API.Features.Pools;
using LegacyLab.API.Features.Wrappers;

namespace LegacyLab.API.Features.Store;

public abstract class DataStore
{
    private static readonly Dictionary<Type, Dictionary<Player, DataStore>> StoreInstances = [];

    /// <summary>
    /// Gets the <see cref="DataStore"/> for the specified <see cref="Player"/>, or creates a new one if it doesn't exist.
    /// </summary>
    /// <param name="player">The <see cref="Player"/> to get the <see cref="DataStore"/> for.</param>
    /// <typeparam name="TStore">The type of the <see cref="DataStore"/>.</typeparam>
    /// <returns>The <see cref="DataStore"/> for the specified <see cref="Player"/>.</returns>
    public static TStore GetOrAdd<TStore>(Player player)
        where TStore : DataStore
    {
        Type type = typeof(TStore);

        if (!DataStoreManager.IsRegistered<TStore>())
        {
            DataStoreManager.RegisterStore<TStore>();
        }

        if (!StoreInstances.TryGetValue(type, out Dictionary<Player, DataStore>? playerStores))
        {
            playerStores = [];
            StoreInstances[type] = playerStores;
        }

        if (playerStores.TryGetValue(player, out DataStore store))
        {
            return (TStore)store;
        }

        store = (TStore)Activator.CreateInstance(type, player);
        playerStores[player] = store;

        return (TStore)store;
    }

    /// <summary>
    /// Destroys the <see cref="DataStore"/> for the specified <see cref="Player"/>.
    /// </summary>
    /// <param name="player">The <see cref="Player"/> to destroy the <see cref="DataStore"/> for.</param>
    /// <typeparam name="TStore">The type of the <see cref="DataStore"/>.</typeparam>
    internal static void Destroy<TStore>(Player player)
        where TStore : DataStore
    {
        if (!StoreInstances.TryGetValue(typeof(TStore), out Dictionary<Player, DataStore> playerStores))
        {
            return;
        }

        if (!playerStores.TryGetValue(player, out DataStore store))
        {
            return;
        }

        store.Destroy();
    }

    /// <summary>
    /// Destroys all instances of the <see cref="DataStore"/> for the specified type.
    /// </summary>
    /// <typeparam name="TStore">The type of the <see cref="DataStore"/>.</typeparam>
    internal static void DestroyAll<TStore>()
    {
        List<DataStore> storesToRemove = ListPool<DataStore>.Shared.Rent(StoreInstances.SelectMany(static entry =>
            entry.Value.Where(static playerStore => playerStore.Value.GetType() == typeof(TStore)).Select(playerStore => playerStore.Value)));

        foreach (DataStore store in storesToRemove)
        {
            store.Destroy();
        }

        ListPool<DataStore>.Shared.Return(storesToRemove);
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="DataStore"/> class.
    /// </summary>
    /// <param name="owner">The <see cref="Player"/> that this instance is associated with.</param>
    protected DataStore(Player owner)
    {
        Owner = owner;
        InternalOnInstanceCreated();
    }

    /// <summary>
    /// Gets the <see cref="Player"/> that this instance is associated with.
    /// </summary>
    public Player Owner { get; internal set; }

    /// <summary>
    /// Destroys this instance of the <see cref="CustomDataStore"/>.
    /// </summary>
    internal void Destroy()
    {
        OnInstanceDestroyed();
        StoreInstances[GetType()].Remove(Owner);
    }

    /// <summary>
    /// Called when a new instance of the <see cref="CustomDataStore"/> is created.
    /// </summary>
    protected virtual void OnInstanceCreated()
    {
    }

    /// <summary>
    /// Called when an instance of the <see cref="CustomDataStore"/> is going to be destroyed.
    /// </summary>
    protected virtual void OnInstanceDestroyed()
    {
    }

    private void InternalOnInstanceCreated() => OnInstanceCreated();
}
