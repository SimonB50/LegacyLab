using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;

#if SERVER_LE_5 || SERVER_LE_7
using System.Threading;
#else
using System.Threading.Tasks;
#endif

using LegacyLab.API.Features.Wrappers;

namespace LegacyLab.API.Features.Store;

public static class DataStoreManager
{
    private static readonly List<Type> RegisteredStores = [];
    private static readonly Dictionary<Type, MethodInfo> GetOrAddMethods = [];
    private static readonly Dictionary<Type, MethodInfo> DestroyMethods = [];
    private static readonly Dictionary<Type, MethodInfo> DestroyAllMethods = [];

    /// <summary>
    /// Registers a data store.
    /// </summary>
    /// <typeparam name="T">The type of the data store.</typeparam>
    /// <returns>Whether the store was successfully registered.</returns>
    public static bool RegisterStore<T>()
        where T : DataStore
    {
        Type type = typeof(T);
        if (RegisteredStores.Contains(type))
        {
            return false;
        }

        MethodInfo? getOrAddMethod = typeof(DataStore).GetMethod(nameof(DataStore.GetOrAdd), BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
        if (getOrAddMethod == null)
        {
            return false;
        }

        getOrAddMethod = getOrAddMethod.MakeGenericMethod(type);
        GetOrAddMethods.Add(type, getOrAddMethod);

        MethodInfo? destroyMethod = typeof(DataStore).GetMethod(nameof(DataStore.Destroy), BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
        if (destroyMethod == null)
        {
            return false;
        }

        destroyMethod = destroyMethod.MakeGenericMethod(type);
        DestroyMethods.Add(type, destroyMethod);

        MethodInfo? destroyAllMethod = typeof(DataStore).GetMethod(nameof(DataStore.DestroyAll), BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
        if (destroyAllMethod == null)
        {
            return false;
        }

        destroyAllMethod = destroyAllMethod.MakeGenericMethod(type);
        DestroyAllMethods.Add(type, destroyAllMethod);

        RegisteredStores.Add(type);

        return true;
    }

    /// <summary>
    /// Unregisters a data store.
    /// </summary>
    /// <typeparam name="T">The type of the data store.</typeparam>
    public static void UnregisterStore<T>()
        where T : DataStore
    {
        Type type = typeof(T);

        if (DestroyAllMethods.TryGetValue(type, out MethodInfo? method))
        {
            method.Invoke(null, null);
        }

        DestroyAllMethods.Remove(type);
        RegisteredStores.Remove(type);
        GetOrAddMethods.Remove(type);
        DestroyMethods.Remove(type);
    }

    /// <summary>
    /// Method used to initialize stores when a new player joins the server.
    /// </summary>
    /// <param name="player">The player added to the game.</param>
    internal static void AddPlayer(Player player)
    {
        foreach (Type storeType in RegisteredStores)
        {
            GetOrAddMethods[storeType].Invoke(null, [player]);
        }
    }

    /// <summary>
    /// Method used to destroy stores when an existing player leaves the server.
    /// </summary>
    /// <param name="player">The player removed from the game.</param>
    internal static void RemovePlayer(Player player)
    {
        foreach (Type storeType in RegisteredStores)
        {
            DestroyMethods[storeType].Invoke(null, [player]);
        }
    }

    /// <summary>
    /// Whether the store type had been registered.
    /// </summary>
    /// <param name="type">The <see cref="Type"/> of the store.</param>
    /// <returns><see langword="true"/> if registered; otherwise <see langword="false"/>.</returns>
    internal static bool IsRegistered(Type type) => RegisteredStores.Contains(type);

    /// <summary>
    /// Whether the store type had been registered.
    /// </summary>
    /// <typeparam name="T">The stores type.</typeparam>
    /// <returns><see langword="true"/> if registered; otherwise <see langword="false"/>.</returns>
    internal static bool IsRegistered<T>() => IsRegistered(typeof(T));
}
