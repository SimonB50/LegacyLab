using System.Text;

using LegacyLab.API.Events.Patches.RemoteAdmin;

using Player = LegacyLab.API.Features.Wrappers.Player;

namespace LegacyLab.ExamplePlugin;

public partial class ExamplePlugin
{
    /// <summary>
    /// Tests <see cref="Player.SpectatedPlayer"/>: lists every dead player and whom their client says it is watching (v11+).
    /// </summary>
    /// <param name="ctx">The Remote Admin command context.</param>
    private void OnSpectatorsCommand(RaContext ctx)
    {
        StringBuilder sb = new("[SPECTATORS] (Player.SpectatedPlayer, v11+; always 'nobody' on older versions)\n");
        int count = 0;
        foreach (Player player in Player.List)
        {
            if (player == null || player.IsAlive)
                continue;

            Player target = player.SpectatedPlayer;
            sb.AppendLine($"  {player.Nickname} (ID: {player.Id}) -> {(target != null ? $"{target.Nickname} (ID: {target.Id})" : "nobody")}");
            count++;
        }

        if (count == 0)
            sb.AppendLine("  No dead players.");

        ctx.Reply(sb.ToString().TrimEnd(), true);
    }

    /// <summary>
    /// Tests <see cref="Player.Cuffer"/> / <see cref="Player.IsCuffed"/>: lists handcuffed players and their cuffers (all versions).
    /// </summary>
    /// <param name="ctx">The Remote Admin command context.</param>
    private void OnCuffsCommand(RaContext ctx)
    {
        StringBuilder sb = new("[CUFFS] (Player.Cuffer / IsCuffed)\n");
        int count = 0;
        foreach (Player player in Player.List)
        {
            if (player == null || !player.IsCuffed)
                continue;

            Player cuffer = player.Cuffer;
            sb.AppendLine($"  {player.Nickname} (ID: {player.Id}) <- cuffed by {cuffer?.Nickname} (ID: {cuffer?.Id})");
            count++;
        }

        if (count == 0)
            sb.AppendLine("  Nobody is handcuffed.");

        sb.Append($"Blocking: cuff={(BlockCuffing ? "ON" : "off")}, uncuff={(BlockUncuffing ? "ON" : "off")} (EVENTBLOCK cuff|uncuff)");
        ctx.Reply(sb.ToString(), true);
    }
}
