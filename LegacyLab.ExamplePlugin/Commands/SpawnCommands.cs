using LegacyLab.API.Events.Patches.RemoteAdmin;
using LegacyLab.API.Features.Commands;

namespace LegacyLab.ExamplePlugin;

public partial class ExamplePlugin
{
    /// <summary>
    /// Gets or sets the position every spawning player is moved to (see <c>ExampleEvents.OnPlayerSpawning</c>), or <see langword="null"/>.
    /// </summary>
    public static float[] ForcedSpawnPosition { get; set; }

    /// <summary>
    /// Tests <c>PlayerSpawning</c>: <c>SPAWNPOS &lt;PlayerId&gt;</c> stores that player's position as the spawn for everyone,
    /// <c>SPAWNPOS clear</c> restores normal spawns, <c>SPAWNPOS</c> shows the current state.
    /// </summary>
    /// <param name="context">The command context.</param>
    [Command("SPAWNPOS", CommandType.RemoteAdmin, Description = "Moves every spawn to a player's current position (PlayerSpawning test), or 'clear' to undo.", Usage = "%player%/clear")]
    private void OnSpawnPosCommand(CommandContext context)
    {
        var ctx = new RaStyleArgs(context);

        if (ctx.Targets.Count > 0)
        {
            var target = ctx.Targets[0];
            ForcedSpawnPosition = new[] { target.PositionX, target.PositionY, target.PositionZ };
            ctx.Reply($"[SPAWNPOS] Every spawn now goes to {target.Nickname}'s position {FormatSpawn()}. Use SPAWNPOS clear to undo.", true);
            return;
        }

        if (string.Equals(ctx.XValue, "clear", System.StringComparison.OrdinalIgnoreCase))
        {
            ForcedSpawnPosition = null;
            ctx.Reply("[SPAWNPOS] Normal spawnpoints restored.", true);
            return;
        }

        ctx.Reply(
            $"[SPAWNPOS] Forced spawn: {(ForcedSpawnPosition != null ? FormatSpawn() : "off")}\n" +
            "Usage: SPAWNPOS <PlayerId> | SPAWNPOS clear (PlayerSpawning event, v6+)",
            true);
    }

    private static string FormatSpawn() =>
        $"({ForcedSpawnPosition[0]:0.0}, {ForcedSpawnPosition[1]:0.0}, {ForcedSpawnPosition[2]:0.0})";
}
