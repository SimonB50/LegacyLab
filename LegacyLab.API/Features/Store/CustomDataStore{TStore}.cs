using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

#if SERVER_LE_5 && SERVER_LE_7
using System.Threading;
#else
using System.Threading.Tasks;
#endif

using LegacyLab.API.Features.Wrappers;

namespace LegacyLab.API.Features.Store;

/// <summary>
/// Represents a Custom Data Store that plugins can use to store data with a player.
/// </summary>
/// <typeparam name="TStore">The type of the <see cref="DataStore"/>.</typeparam>
public abstract class DataStore<TStore> : DataStore
    where TStore : DataStore<TStore>
{
    /// <summary>
    /// Gets the <see cref="DataStore"/> for the specified <see cref="Player"/>.
    /// </summary>
    /// <param name="player">The <see cref="Player"/> to get the <see cref="DataStore"/> for.</param>
    /// <returns>The <see cref="DataStore"/> for the specified <see cref="Player"/>.</returns>
    public static TStore Get(Player player) => GetOrAdd<TStore>(player);

    /// <summary>
    /// Initializes a new instance of the <see cref="DataStore"/> class.
    /// </summary>
    /// <param name="owner">The <see cref="Player"/> that this instance is associated with.</param>
    protected DataStore(Player owner)
        : base(owner)
    {
    }
}
