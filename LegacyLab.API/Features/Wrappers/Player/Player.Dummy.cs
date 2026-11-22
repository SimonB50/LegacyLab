namespace LegacyLab.API.Features.Wrappers;

public partial class Player
{
    /// <summary>
    /// Gets whether this player is a server-controlled <see cref="Wrappers.Dummy"/>.
    /// </summary>
    public bool IsDummy => Dummy.IsDummy(GameObject);

    /// <summary>
    /// Gets the dummy behind this player, or <see langword="null"/> for real players.
    /// </summary>
    public Dummy Dummy => Dummy.Get(GameObject);
}
