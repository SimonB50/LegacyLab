using System.Collections.Generic;
using System.Text;

using LegacyLab.API.Features.Commands;
using LegacyLab.API.Features.Wrappers;

using RoleType = LegacyLab.API.Enums.RoleType;

namespace LegacyLab.ExamplePlugin;

public partial class ExamplePlugin
{
    private const string DummyUsage = "DUMMY spawn [nickname] [role] | list | destroy <id|all> | role <id> <role> | bring <id|all> | info <id>";

    [Command("DUMMY", CommandType.RemoteAdmin, Aliases = new[] { "dummies" }, Description = "Tests dummies (server-controlled fake players).", Usage = "spawn [nickname] [role] | list | destroy <id|all> | role <id> <role> | bring <id|all> | info <id>")]
    private void OnDummyCommand(CommandContext ctx)
    {
        if (!Dummy.IsSupported)
        {
            ctx.Reply("[DUMMY] Dummies are not supported on this game version yet (v13).", false);
            return;
        }

        string action = ctx.GetArgument(0, "list").ToLowerInvariant();
        switch (action)
        {
            case "spawn":
            {
                string nickname = ctx.GetArgument(1, "Dummy");
                RoleType role = RoleType.Tutorial;
                string roleArg = ctx.GetArgument(2);
                if (!string.IsNullOrEmpty(roleArg) && !RoleType.TryParse(roleArg, out role))
                {
                    ctx.Reply("[DUMMY] Unknown role. " + DummyUsage, false);
                    return;
                }

                Dummy dummy = Dummy.Spawn(nickname, role);
                if (dummy == null)
                {
                    ctx.Reply("[DUMMY] Spawning failed (see the server console).", false);
                    return;
                }

                // The role is applied on the next frame; bring the dummy to the sender a moment later.
                Player sender = ctx.Sender;
                if (sender != null)
                {
                    LegacyLab.API.Features.Timing.CallDelayed(0.5f, () =>
                    {
                        if (dummy.IsValid && Player.Get(sender.Id) != null)
                            dummy.Player.Teleport(sender.PositionX, sender.PositionY, sender.PositionZ);
                    });
                }

                ctx.Reply($"[DUMMY] Spawned '{nickname}' (ID {dummy.Player?.Id}) as {role}; it will appear next to you.", true);
                return;
            }

            case "list":
            {
                List<Dummy> dummies = Dummy.List;
                StringBuilder sb = new($"[DUMMY] {dummies.Count} dummy/dummies:");
                foreach (Dummy dummy in dummies)
                    sb.Append('\n').Append(Describe(dummy));

                ctx.Reply(sb.ToString(), true);
                return;
            }

            case "destroy":
            {
                List<Dummy> targets = FindDummies(ctx.GetArgument(1));
                foreach (Dummy dummy in targets)
                    dummy.Destroy();

                ctx.Reply($"[DUMMY] Destroyed {targets.Count} dummy/dummies.", targets.Count > 0);
                return;
            }

            case "role":
            {
                List<Dummy> targets = FindDummies(ctx.GetArgument(1));
                if (targets.Count == 0 || !RoleType.TryParse(ctx.GetArgument(2), out RoleType role))
                {
                    ctx.Reply("Usage: DUMMY role <id|all> <role>", false);
                    return;
                }

                foreach (Dummy dummy in targets)
                    dummy.Player.SetRole(role);

                ctx.Reply($"[DUMMY] Set {targets.Count} dummy/dummies to {role}.", true);
                return;
            }

            case "bring":
            {
                List<Dummy> targets = FindDummies(ctx.GetArgument(1));
                if (ctx.Sender == null || targets.Count == 0)
                {
                    ctx.Reply("Usage: DUMMY bring <id|all> (in game)", false);
                    return;
                }

                foreach (Dummy dummy in targets)
                    dummy.Player.Teleport(ctx.Sender.PositionX, ctx.Sender.PositionY, ctx.Sender.PositionZ);

                ctx.Reply($"[DUMMY] Brought {targets.Count} dummy/dummies to you.", true);
                return;
            }

            case "info":
            {
                List<Dummy> targets = FindDummies(ctx.GetArgument(1));
                if (targets.Count == 0)
                {
                    ctx.Reply("Usage: DUMMY info <id>", false);
                    return;
                }

                Player p = targets[0].Player;
                ctx.Reply($"[DUMMY] {Describe(targets[0])}\nIsDummy={p.IsDummy}, UserId={p.UserId}, HP={p.Health}/{p.MaxHP}, Alive={p.IsAlive}, Team={p.Team}", true);
                return;
            }

            default:
                ctx.Reply("Usage: " + DummyUsage, false);
                return;
        }
    }

    private static List<Dummy> FindDummies(string arg)
    {
        List<Dummy> result = new();
        if (string.IsNullOrEmpty(arg))
            return result;

        if (arg.Equals("all", System.StringComparison.OrdinalIgnoreCase))
            return Dummy.List;

        if (int.TryParse(arg, out int id))
        {
            Dummy dummy = Dummy.List.Find(d => d.Player != null && d.Player.Id == id);
            if (dummy != null)
                result.Add(dummy);
        }

        return result;
    }

    private static string Describe(Dummy dummy)
    {
        Player p = dummy.Player;
        return p == null
            ? "(destroyed)"
            : $"#{p.Id} '{p.Nickname}' role {p.RoleType}, room {p.Room?.Name ?? "?"} ({p.PositionX:0.0}, {p.PositionY:0.0}, {p.PositionZ:0.0})";
    }
}
