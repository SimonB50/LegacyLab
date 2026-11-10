# In-Game Testing

LegacyLab compiles for 9 game versions, but the build cannot prove that a Harmony patch hooks the right moment or that
a client reacts as expected. Every event and feature therefore ships with test code in `LegacyLab.ExamplePlugin`, and
this page lists how to exercise it and what has already been confirmed on a real server.

- [Setup](#setup)
- [Which versions to test](#which-versions-to-test)
- [Verification status](#verification-status)
- [Test scenarios](#test-scenarios)
- [EVENTBLOCK reference](#eventblock-reference)

See [Events.md](Events.md) for what each event does.

---

## Setup

1. `.\build.ps1` (or `.\build.ps1 -Versions 5,8,13`).
2. Install the patched `Assembly-CSharp.dll` from `bin\Debug\v{N}\` (see the README).
3. Copy `LegacyLab.ExamplePlugin.dll` into the server's plugin folder.
4. Watch the server console: every ExamplePlugin event handler logs a line starting with
   `[ExamplePlugin] (EventModule)`, and blocked actions log a yellow `Blocked ... (EVENTBLOCK active)` warning.

ExamplePlugin layout: event handlers live in `Events/` (one `partial class ExampleEvents`, split by category:
`ServerEvents.cs`, `PlayerEvents.cs`, `RoundEvents.cs`, `FacilityEvents.cs`), test commands in `Commands/`.

---

## Which versions to test

The game changed its internals in a few big steps; testing one version per step covers most of the code paths:

| Version | Why |
| :--- | :--- |
| **v5** | Oldest; UNET, client-authoritative spawn, `QueryProcessor` Remote Admin. |
| **v6 or v7** | First server-side spawnpoints (`PlayerSpawning`), last UNET versions with old handcuffs. |
| **v8** | First player console (`.cmd`), last pre-Mirror Remote Admin path. |
| **v9 or v10** | Mirror, `CommandProcessor`, `CufferId` handcuffs with automatic release. |
| **v11** | `InventorySystem`, `DisarmedPlayers`, first server-known spectator target. |
| **v13** (or v12) | `PlayerRoles`; role/spawn/spectator code rewritten. |

---

## Verification status

`✔` confirmed in game · `–` not available on that version · empty = not tested yet.

| Feature | v5 | v6 | v7 | v8 | v9 | v10 | v11 | v12 | v13 |
| :--- | :-: | :-: | :-: | :-: | :-: | :-: | :-: | :-: | :-: |
| Handler exception isolation | ✔ | | | | | | | | |
| `RemoteAdminCommandExecuting` (log + block) | ✔ | | | | | | | | |
| `ConsoleCommandExecuting` (`lltest`) | ✔ | | | | | | | | |
| `PlayerConsoleCommandExecuting` (`.lltest`) | – | – | – | | | | | | |
| `PlayerSpawning` (`SPAWNPOS`) | – | | | | | | | | |
| `PlayerChangedSpectatedPlayer` / `SpectatedPlayer` | – | – | – | – | – | – | | | |
| `PlayerHandcuffing` / `PlayerUncuffing` / `Cuffer` | | | | | | | | | |

Update this table when a test passes (or note the failure in the scenario below).

---

## Test scenarios

### Handler exception isolation

1. `EVENTBLOCK exception on`
2. Run any Remote Admin command (e.g. `GOD 2`), `lltest` in the server console, and `.lltest` in a player console (v8+).
3. **Expected:** a red `[ExamplePlugin] [ERROR] Handler LegacyLab.ExamplePlugin.ThrowingTestEvents.On... threw while
   handling event '...'` with a stack trace, **and** the normal `(EventModule)` log line from `ExampleEvents`, **and** the
   command still runs.
4. `EVENTBLOCK clear`

`ThrowingTestEvents` is deliberately a separate `EventModule`: the test needs a second module on the same event.

### Command events

| Step | Expected |
| :--- | :--- |
| Run any RA command | `RA command from <nick>: <CMD> [...]` in the server console. |
| `EVENTBLOCK racmd on`, then e.g. `GOD 2` | Panel shows (red) `GOD is blocked by ExamplePlugin (EVENTBLOCK racmd).` `EVENTBLOCK` and `REQUEST_DATA` are never blocked. |
| `EVENTBLOCK racmd off` | Commands work again. |
| Server console: `lltest abc` | `ExamplePlugin handled 'lltest' (args: 1): abc` instead of the game's answer. |
| v9+ server console: `/god 2` | Two log lines: console command **and** RA command. |
| v8+ player console: `.lltest x` | Green reply with nickname and role. |
| v8+ player console: `.lltestfail` | Red reply. |

### `PlayerSpawning` (v6+)

1. Stand somewhere and run `SPAWNPOS <your id>`.
2. Spawn someone (`forceclass <id> <role>` or a respawn wave).
3. **Expected:** they appear at the stored position; console shows `is spawning as <role> at (...)` and
   `Moved spawn of ... (SPAWNPOS active)`.
4. `SPAWNPOS clear` restores normal spawnpoints; `SPAWNPOS` alone shows the state.

### `PlayerChangedSpectatedPlayer` (v11+)

1. Die, then cycle through players as a spectator.
2. **Expected:** `Spectator <nick> switched: A -> B` in the server console and
   `[ExamplePlugin] You are now watching B (was A).` in your game console.
3. RA `SPECTATORS` lists dead players and whom they watch (always `nobody` before v11).

### Handcuffs (all versions)

| Step | Expected |
| :--- | :--- |
| Cuff a player (e.g. MTF with the disarmer held, on a Class-D) | `<cuffer> is handcuffing <target>`; RA `CUFFS` lists the pair. |
| Free them | `<target> is being released (cuffer: <cuffer>, automatic: False)`. |
| v9+: cuffer dies or walks far away | Release with `automatic: True`. |
| v9+: force-class the cuffed player | Release with `automatic: True`. |
| v10+: RA `release <id>` | Release with `automatic: False`; `EVENTBLOCK uncuff on` blocks it. |
| `EVENTBLOCK cuff on`, try to cuff | Cuffing fails; on v5–v8 the target also keeps their items. |
| `EVENTBLOCK uncuff on`, try to free | Freeing fails; automatic releases still happen. |
| `EVENTBLOCK clear` | Normal behaviour. |

### Network hot paths (after the 2026-11-10 optimisation pass)

These paths were rewritten without reflection/allocations; behaviour must be unchanged. Use two players.

| Version | Step | Expected |
| :--- | :--- | :--- |
| v5–v6 | `TESTNET <id> hide`, then `show` | The player disappears for others and comes back (per-receiver position messages, `NetworkHelper.SendUpdateVarsMessage`). |
| v5–v8 | `TESTNET <id> fakenick ...` / `fakeapp ...` | The fake nickname/appearance is shown only to the chosen observer. |
| v5–v8 | Switch items / reload while an item block is active (`EVENTBLOCK use` etc.) | The client is resynced as before. |
| v7–v8 | `TESTNET <id> hide`, rejoin with the observer, hide again | Still hidden for the right receiver (connection → player map). |
| v9–v11 | `TESTNET <id> hide`, then `show` | Same as above (transmit buffer read directly). |
| v12–v13 | `SyncingPosition` (direct field reads) | ExamplePlugin no longer subscribes to it; verify with the plugin that uses the event. |

---

## EVENTBLOCK reference

`EVENTBLOCK <toggle> [on|off]` (aliases `eblock`, `testblock`); without `on`/`off` the toggle flips.
`EVENTBLOCK` alone prints the status, `EVENTBLOCK clear` resets everything.

| Toggle | Blocks |
| :--- | :--- |
| `shoot`, `reload`, `use`, `throw`, `pickup`, `drop` | The matching item/weapon events. |
| `mute`, `ban` | `PlayerMuting` / `PlayerBanning` (RA replies with the plugin's reason). |
| `hurt`, `die`, `role`, `escape` | Damage, death, role change, escape. |
| `elevator`, `tesla`, `respawn`, `914` | Elevators, tesla gates, respawn waves, SCP-914. |
| `cuff`, `uncuff` | Handcuffing / manual uncuffing. |
| `racmd` | Every RA command except `EVENTBLOCK` and `REQUEST_DATA`. |
| `exception` | Not a block: makes `ThrowingTestEvents` throw from the command handlers. |
| `all` | All item/combat/role/map toggles above (not `racmd`, `exception`, `cuff`, `uncuff`). |
