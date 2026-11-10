# Commands

LegacyLab offers two ways to add commands. Both work identically on every supported game version (`v5`–`v13`); they differ in purpose.

| | `[Command]` attribute | `Hooks.Register` |
| :--- | :--- | :--- |
| **Use it for** | Your plugin's **own** commands. | **Intercepting existing game commands** (`GOD`, `BAN`, `MUTE`, ...). |
| **Sources** | Remote Admin, server console, player console (`.cmd`, `v8+`). | Remote Admin only. |
| **Features** | Automatic registration and removal, permissions, aliases, usage, `Reply()`, player-argument parsing, exception isolation. | `RaContext` with the targets selected in the panel, per-target `Deny()`, letting the game command continue. |

For in-game verification see [In-Game Testing](Testing.md#11-attribute-commands).

---

## `[Command]` Attribute

```csharp
using LegacyLab.API.Features.Commands;
using LegacyLab.API.Features.Wrappers;

public static class MyCommands
{
    [Command("heal", CommandType.RemoteAdmin | CommandType.ServerConsole,
             Aliases = new[] { "hp" },
             Permission = "myplugin.heal",
             Description = "Heals players.",
             Usage = "<players>")]
    public static void Heal(CommandContext ctx)
    {
        if (ctx.Arguments.Length == 0)
        {
            ctx.ReplyUsage();
            return;
        }

        foreach (Player player in ctx.GetPlayers(0))
            player.Heal();

        ctx.Reply("Done!");
    }
}
```

### Rules

- The method must be `void Name(CommandContext ctx)`. It can be **static**, or an **instance** method of a class with a parameterless constructor (one instance is created and kept, so fields keep state), or of the plugin class itself (the plugin instance is used).
- Every `[Command]` method in a plugin's assembly is registered when the plugin is enabled (`Plugin.AutoRegisterCommands`, default `true`) and removed after `OnDisabled()`. Other types can be registered with `CommandManager.Register(type, instance)`.
- Names are case-insensitive and must not contain spaces. A name or alias already used for the same source — by another `[Command]` or (for Remote Admin) by `Hooks.Register` — is refused with a warning instead of being silently taken over.
- On `v11+` the description, usage and aliases also appear in the Remote Admin panel's command list.
- Commands run **after** the command events (`RemoteAdminCommandExecuting`, `ConsoleCommandExecuting`, `PlayerConsoleCommandExecuting`): a plugin that blocks the event also blocks the command, and event handlers see every command typed.

> [!TIP]
> `LegacyLab.ExamplePlugin` registers all its test commands with `[Command]` (see `Commands/`); only its `GOD` hook still uses `Hooks.Register`, because it intercepts the game's own command.

### `CommandAttribute`

| Property | Description |
| :--- | :--- |
| `Name` (constructor) | The command name. |
| `Types` (constructor) | `CommandType` flags: `RemoteAdmin` (panel, and `/cmd` in the server console on `v9+`), `ServerConsole`, `PlayerConsole` (`v8+`), `All`. Default: `RemoteAdmin`. |
| `Aliases` | Other names. |
| `Permission` | Permission node from `permissions.yml`. Missing permission → red reply, the method is not called. The server console has every permission. |
| `Description` | Short description (Remote Admin help on `v11+`). |
| `Usage` | Argument description used by `ReplyUsage()`. |

### `CommandContext`

| Member | Description |
| :--- | :--- |
| `Sender` | The player, or `null` for the server console (`IsServerConsole`). |
| `Source` | Where it was typed (single `CommandType` flag). |
| `UsedName` | The name or alias as typed. |
| `Arguments`, `GetArgument(i, fallback)`, `GetText(start)` | The words after the command name; `GetText` joins the rest (messages, reasons). |
| `GetPlayers(i)` | Players from argument `i`: dot-separated ids as sent by the Remote Admin panel (`2.5.7`), `*` for everyone, or part of a nickname. |
| `Reply(message, success = true)` | The answer (panel, server console or player console). Without a reply the sender sees `Done.`. |
| `ReplyUsage()` | Answers `Usage: <name> <Usage>` as a failure. |
| `Command` | The registered `CommandInfo` (name, aliases, permission, owner plugin, ...). |

### Errors

An exception thrown by a command is logged with the plugin's name as the prefix and the sender gets a red `Command failed: <message>` reply. An invalid method signature is reported when the plugin is enabled and the command is skipped.

---

## `Hooks.Register` (intercepting game commands)

`LegacyLab.API.Events.Patches.RemoteAdmin.Hooks.Register(program, handler, description, usage, aliases, permission)` runs `handler(RaContext)` before a Remote Admin command — including the game's own. The context exposes the targets chosen in the panel (`Targets`), `XValue`, `Reason`, `Arguments`, and lets the handler:

- answer and stop the command: `ctx.Reply(message, success)`;
- stop it with an error: `ctx.Deny(message)`;
- remove single targets: `ctx.Deny(player, message)` (the game command continues for the others).

LegacyLab itself uses it for `PlayerBanning` / `PlayerMuting`. Prefer `[Command]` for anything that is not an existing game command.
