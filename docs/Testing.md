# In-Game Testing & Verification

LegacyLab compiles against **9 major game versions (`v5` through `v13`)**, but compile-time success does not guarantee that Harmony runtime patches intercept the exact intended IL offset or that network packets behave identically across all client versions.

To validate stability and event firing under live conditions, every feature and event category ships with comprehensive verification test handlers and diagnostic commands in **`LegacyLab.ExamplePlugin`**. This document describes how to execute the test suite, test scenarios, and track verification status.

For a complete reference on all events, arguments, and version quirks, see [Events Reference](Events.md).

---

## Table of Contents

- [Quick Setup](#quick-setup)
- [Target Test Versions](#target-test-versions)
- [Verification Matrix](#verification-matrix)
- [Test Scenarios](#test-scenarios)
  - [1. Handler Exception Isolation](#1-handler-exception-isolation)
  - [2. Command Events & Interception](#2-command-events--interception)
  - [3. Player Spawning Interception (v6+)](#3-player-spawning-interception-v6)
  - [4. Spectator Tracking (v11+)](#4-spectator-tracking-v11)
  - [5. Handcuffs & Automatic Release (All Versions)](#5-handcuffs--automatic-release-all-versions)
  - [6. Network Hot Paths (Performance Regression Checks)](#6-network-hot-paths-performance-regression-checks)
  - [7. Ragdolls (All Versions)](#7-ragdolls-all-versions)
  - [8. Grenades & Flashbangs](#8-grenades--flashbangs)
  - [9. Lockers & Generators](#9-lockers--generators)
  - [10. Scheduler (Timing)](#10-scheduler-timing)
  - [11. Attribute Commands](#11-attribute-commands)
- [EVENTBLOCK Diagnostic Command Reference](#eventblock-diagnostic-command-reference)

---

## Quick Setup

1. **Build the Target Version:**
   ```powershell
   # Build all versions, or specify the versions you want to test:
   .\build.ps1 -Versions 5, 8, 13
   ```

2. **Deploy the Patched Assembly:**
   Copy the patched `Assembly-CSharp.dll` from:
   ```text
   bin\Debug\v{MajorVersion}\Assembly-CSharp.dll
   ```
   into your server's `SCPSL_Data/Managed/Assembly-CSharp.dll` (backup the original first).

3. **Deploy ExamplePlugin:**
   Copy `LegacyLab.ExamplePlugin.dll` from:
   ```text
   bin\Debug\v{MajorVersion}\LegacyLab.ExamplePlugin.dll
   ```
   into your server's plugin directory (`%AppData%\LegacyLab\global\plugins\` or `~/.config/LegacyLab/global/plugins/`).

4. **Monitor Server Console Output:**
   - Every active `ExamplePlugin` event handler logs diagnostic output prefixed with:
     ```text
     [ExamplePlugin] (EventModule) ...
     ```
   - When an action is blocked via testing toggles, a yellow warning is printed:
     ```text
     Blocked {Action} (EVENTBLOCK active)
     ```

> [!NOTE]
> **ExamplePlugin Architecture:**
> - Handlers are defined in `LegacyLab.ExamplePlugin/Events/` under `partial class ExampleEvents`, split logically by category (`ServerEvents.cs`, `PlayerEvents.cs`, `RoundEvents.cs`, `FacilityEvents.cs`).
> - Diagnostic Remote Admin and server commands are located in `LegacyLab.ExamplePlugin/Commands/`.

---

## Target Test Versions

Because the SCP:SL server architecture evolved in distinct stages, testing one version per milestone provides comprehensive coverage across the codebase:

| Version | Architectural Milestone | Key Areas Validated |
| :---: | :--- | :--- |
| **`v5`** | Mono .NET 3.5, UNet networking | Oldest supported engine, client-authoritative spawnpoints, legacy `QueryProcessor` Remote Admin. |
| **`v6` / `v7`** | Early .NET 4.7.2, UNet | First server-authoritative spawnpoint handling (`PlayerSpawning`), legacy handcuff mechanics. |
| **`v8`** | Pre-Mirror transition | Introduction of client console commands (`.cmd`), pre-Mirror Remote Admin command handling. |
| **`v9` / `v10`** | Transition to **Mirror** networking | `CommandProcessor`, network scale synchronization, `CufferId` handcuffs with automatic release logic. |
| **`v11`** | `InventorySystem` overhaul | New inventory architecture, `DisarmedPlayers`, first server-reported spectator targets. |
| **`v13`** *(or `v12`)* | `PlayerRoles` & Modern Engine | Modern role and movement architecture (`PlayerRoleManager`, `FpcExtensionMethods`). |

---

## Verification Matrix

**Legend:**
- `✔` Confirmed working on live dedicated server.
- `—` Not applicable / feature not available on that engine version.
- *(empty)* Test pending live confirmation.

| Feature / Event Hook | `v5` | `v6` | `v7` | `v8` | `v9` | `v10` | `v11` | `v12` | `v13` |
| :--- | :---: | :---: | :---: | :---: | :---: | :---: | :---: | :---: | :---: |
| Handler Exception Isolation | ✔ | | | | | | | | |
| `RemoteAdminCommandExecuting` (Log + Block) | ✔ | | | | | | | | |
| `ConsoleCommandExecuting` (`lltest`) | ✔ | | | | | | | | |
| `PlayerConsoleCommandExecuting` (`.lltest`) | — | — | — | | | | | | |
| `PlayerSpawning` (`SPAWNPOS`) | — | | | | | | | | |
| `PlayerChangedSpectatedPlayer` / `SpectatedPlayer` | — | — | — | — | — | — | | | |
| Handcuffs (`PlayerHandcuffing` / `PlayerUncuffing`) | | | | | | | | | |
| Network hot paths (`TESTNET hide`/`fake*`, optimised) | | | | | | | | | |
| `PlayerSpawningRagdoll` (`EVENTBLOCK ragdoll`) | | | | | | | | | |
| `ExplodingGrenade` (`EVENTBLOCK grenade`) | | | | | | | | | |
| `PlayerFlashed` (`EVENTBLOCK flash`) | — | — | — | — | — | — | | | |
| `InteractingLocker` (`EVENTBLOCK locker`) | | | | | | | | | |
| `InteractingGenerator` / `GeneratorActivated` (`EVENTBLOCK generator`) | — | — | — | | | | | | |
| Scheduler (`TIMING`) | | | | | | | | | |
| `[Command]` attribute commands (`llping`, `llheal`, `.llme`) | | | | | | | | | |

---

## Test Scenarios

### 1. Handler Exception Isolation

Verifies that an unhandled exception thrown in one plugin or handler does not crash the server or abort execution of subsequent handlers.

1. **Activate Error Simulation:**
   ```text
   EVENTBLOCK exception on
   ```
2. **Trigger Commands:**
   - Execute any Remote Admin command (e.g. `GOD 2`).
   - Execute `lltest` in the server console.
   - Execute `.lltest` in the player client console (on `v8+`).
3. **Expected Behavior:**
   - A red error log appears in the console indicating the failure:
     ```text
     [ExamplePlugin] [ERROR] Handler LegacyLab.ExamplePlugin.ThrowingTestEvents.On... threw while handling event '...':
     System.InvalidOperationException: ...
     ```
   - The primary `(EventModule)` log from `ExampleEvents` **still prints**.
   - The command executes successfully without crashing.
4. **Clean Up:**
   ```text
   EVENTBLOCK clear
   ```

> [!TIP]
> `ThrowingTestEvents` is isolated into a separate `EventModule` to verify that failure in one module does not impact other registered modules.

---

### 2. Command Events & Interception

Verifies that console and Remote Admin command execution events accurately capture input, allow modification, and can cancel queries with colored responses.

| Step | Action | Expected Output |
| :---: | :--- | :--- |
| **1** | Run any RA command (e.g. `FORCECLASS 1 1`) | Server console logs: `RA command from <nick>: <CMD> [...]`. |
| **2** | Block RA commands: `EVENTBLOCK racmd on`<br>Then run e.g. `GOD 2` | Remote Admin panel displays in red: `GOD is blocked by ExamplePlugin (EVENTBLOCK racmd).`<br>*(Note: `EVENTBLOCK` and `REQUEST_DATA` are never blocked).* |
| **3** | Unblock RA commands: `EVENTBLOCK racmd off` | Commands function normally again. |
| **4** | Server console: `lltest abc` | Console displays `ExamplePlugin handled 'lltest' (args: 1): abc` instead of default engine "Command not found". |
| **5** | `v9+` Server console: `/god 2` | Two events logged: console command execution **and** forwarded Remote Admin command. |
| **6** | `v8+` Player console: `.lltest param` | Client receives a green response displaying player nickname, role, and arguments. |
| **7** | `v8+` Player console: `.lltestfail` | Client receives a red failure response. |

---

### 3. Player Spawning Interception (`v6+`)

Verifies that modifying `Position` in `PlayerSpawningEventArgs` redirects a player's spawn destination.

1. **Record Spawn Coordinate:**
   Stand at any location in the game world and run in Remote Admin:
   ```text
   SPAWNPOS <your_player_id>
   ```
2. **Spawn a Player:**
   Change the player's role (e.g. `forceclass <id> <role>`) or wait for a respawn wave.
3. **Expected Behavior:**
   - The player spawns at the coordinates saved in step 1 instead of standard room spawnpoints.
   - Server console logs:
     ```text
     [ExamplePlugin] is spawning as <Role> at (x, y, z)
     [ExamplePlugin] Moved spawn of <Player> (SPAWNPOS active)
     ```
4. **Clean Up:**
   ```text
   SPAWNPOS clear
   ```
   *(Running `SPAWNPOS` with no arguments prints the current active position).*

---

### 4. Spectator Tracking (`v11+`)

Verifies that spectator target changes are accurately detected and reported on modern game engines.

1. **Enter Spectator State:**
   Die in-game or switch to spectator role (`forceclass <id> Spectator`).
2. **Cycle Spectated Targets:**
   Click to cycle through surviving players.
3. **Expected Behavior:**
   - Server console logs:
     ```text
     [ExamplePlugin] Spectator <Nick> switched: PlayerA -> PlayerB
     ```
   - Client console logs:
     ```text
     [ExamplePlugin] You are now watching PlayerB (was PlayerA).
     ```
4. **Verify Remote Admin Command:**
   Run `SPECTATORS` in Remote Admin to list all dead players and their active spectated targets. *(On `v5`–`v10`, this command reports `nobody` as older clients never send spectator data to the server).*

---

### 5. Handcuffs & Automatic Release (All Versions)

Verifies cuffing, uncuffing, inventory dropping, and automatic release mechanics.

| Step | Action | Expected Output |
| :---: | :--- | :--- |
| **1** | Disarm a player (e.g. MTF holding disarmer on a Class-D) | Console logs: `<Cuffer> is handcuffing <Target>`.<br>Remote Admin `CUFFS` lists the active cuff pair. |
| **2** | Release the player manually | Console logs: `<Target> is being released (cuffer: <Cuffer>, automatic: False)`. |
| **3** | `v9+`: Cuffer dies or walks away while target is cuffed | Automatic release triggered: `<Target> is being released (cuffer: <Cuffer>, automatic: True)`. |
| **4** | `v9+`: Force-class the cuffed player (`forceclass <id> <role>`) | Automatic release: `automatic: True`. |
| **5** | `v10+`: Remote Admin `release <id>` | Release with `automatic: False`; blocked while `EVENTBLOCK uncuff on`. |
| **6** | Block cuffing: `EVENTBLOCK cuff on`, then attempt to cuff | Handcuffing is denied. On `v5`–`v8`, the target retains their inventory items rather than dropping them. |
| **7** | Block uncuffing: `EVENTBLOCK uncuff on`, then attempt manual release | Manual release fails. Automatic releases still occur. |
| **8** | Clean up: `EVENTBLOCK clear` | Restores normal server mechanics. |

> [!NOTE]
> Admin cuffs without a cuffer (`v10` `ForceCuff`, `v11+` RA `disarm`) do not raise `PlayerHandcuffing`, but `Player.IsCuffed` reports them (and `CUFFS` lists them with an empty cuffer).

---

### 6. Network Hot Paths (Performance Regression Checks)

These paths were rewritten without reflection or per-call allocations; their behaviour must be unchanged. Use at least two players.

| Version | Action | Expected Output |
| :---: | :--- | :--- |
| `v5`–`v6` | `TESTNET <id> hide`, then `TESTNET <id> show` | The player disappears for the other players and comes back (per-receiver position messages via `NetworkHelper.SendUpdateVarsMessage`). |
| `v5`–`v8` | `TESTNET <id> fakenick ...` / `TESTNET <id> fakeapp ...` | The fake nickname/appearance is visible only to the chosen observer. |
| `v5`–`v8` | Switch items / reload while an item block is active (`EVENTBLOCK use`, `EVENTBLOCK reload`) | The client is resynced exactly as before. |
| `v7`–`v8` | `TESTNET <id> hide`, the observer rejoins, then hide again | The player stays hidden for the right receiver (connection → player map). |
| `v9`–`v11` | `TESTNET <id> hide`, then `show` | Same as above (transmit buffer read directly). |
| `v12`–`v13` | `SyncingPosition` (direct field reads) | ExamplePlugin no longer subscribes to this event; verify with a plugin that uses it. |

---

### 7. Ragdolls (All Versions)

| Step | Action | Expected Output |
| :---: | :--- | :--- |
| **1** | Kill a player (e.g. `KILLWITH <id> tesla`) | Console logs: `Ragdoll of <nick> (<role>, cause: <type>) at (x, y, z)` and the body appears. |
| **2** | `EVENTBLOCK ragdoll on`, kill a player | No body; console logs `Blocked ragdoll of <nick> (EVENTBLOCK active)`. |
| **3** | `v5`–`v9`: with the block on, let an SCP kill a player, then end the round | The round summary still counts the SCP kill. |
| **4** | `EVENTBLOCK clear` | Bodies spawn again. |

---

### 8. Grenades & Flashbangs

Give yourself grenades with `INV <id> give <item>` (frag / flash).

| Step | Action | Expected Output |
| :---: | :--- | :--- |
| **1** | Throw a frag grenade | Console logs: `Frag grenade of <thrower> exploding at (x, y, z)` (`unknown player (<role>)` on `v5`). |
| **2** | `v7+`: throw a flashbang | Same log with `Flash`. |
| **3** | `EVENTBLOCK grenade on`, throw a frag next to another player and a door | No damage; `v7+` doors/windows stay intact. Visuals: still shown on `v5`–`v12` (client-side), none on `v13`. `v9`–`v10`: the grenade object disappears. |
| **4** | `v11+`: `EVENTBLOCK flash on`, throw a flashbang at another player | Console logs `<nick> is being flashed by <thrower>` and `Blocked flash`; the player is not blinded. |
| **5** | `EVENTBLOCK clear` | Grenades work normally. |

---

### 9. Lockers & Generators

| Step | Action | Expected Output |
| :---: | :--- | :--- |
| **1** | Use a locker (`v5`–`v7`: take the item from an item locker; `v8+`: open a locker or weapon chamber) | Console logs: `<nick> is using a locker (chamber <n>) at (x, y, z)` (`chamber -1` on `v5`–`v8`). |
| **2** | `EVENTBLOCK locker on`, try again | Nothing happens; console logs `Blocked locker use`. |
| **3** | `v8+`: unlock/open a generator, insert the tablet (`v8`–`v10`) or pull the lever (`v11+`) | Console logs `<nick> generator action: Door` / `Activate`. |
| **4** | `v8+`: let the generator finish | Console logs `Generator at (x, y, z) finished activating.` |
| **5** | `v8+`: `EVENTBLOCK generator on`, try to open or start a generator | Nothing happens; console logs `Blocked generator <action>`. |
| **6** | `EVENTBLOCK clear` | Normal behaviour. |

---

### 10. Scheduler (Timing)

All steps use the Remote Admin `TIMING` command; results are logged to the server console and broadcast to the sender.

| Step | Action | Expected Output |
| :---: | :--- | :--- |
| **1** | `TIMING delay 3` | After ~3 s: `Delayed task ran after 3.0Xs (asked for 3.00s)`. |
| **2** | `TIMING repeat 1 5` | Five messages `Periodic run n/5`, one per second, then it stops by itself. |
| **3** | `TIMING countdown 5` | Coroutine: `Countdown: 5` … `1`, then `Countdown finished.` |
| **4** | `TIMING thread` | `Scheduled from thread X, ran on thread Y (main = Y)` – the callback runs on the main thread. |
| **5** | `TIMING throw` | A red error log for the delayed task (with the `ExamplePlugin` prefix); the periodic task logs runs 1, 2 (plus an error) and 3 – it keeps running after the exception. |
| **6** | `TIMING restart`, then restart the round | After 60 s only `OK: the cancelOnRoundRestart = false task survived` appears. |
| **7** | `TIMING repeat 1 100`, then `TIMING cancel` | The periodic messages stop; `TIMING status` shows no tasks from this command. |

---

### 11. Attribute Commands

On startup the console shows `[ExamplePlugin] Registered 4 command(s).`

| Step | Action | Expected Output |
| :---: | :--- | :--- |
| **1** | `llping a b` in Remote Admin, `llping` in the server console, `.llping` in a player console (`v8+`) | `Pong! Source: RemoteAdmin / ServerConsole / PlayerConsole, sender: ..., 2 argument(s)` (each from its source). |
| **2** | `llheal` without arguments | Red `Usage: llheal <players: ...>`. |
| **3** | As an admin **without** `exampleplugin.heal`: `llheal *` | Red `You don't have permission to use llheal (exampleplugin.heal).` (check with `PERMS check <id> exampleplugin.heal`). |
| **4** | With the permission (or from the server console): `llhp 2` | `Healed 1 player(s).` – alias works. |
| **5** | `.llme` twice in a player console (`v8+`) | Counter goes 1 → 2 (instance command keeps state). |
| **6** | `llthrow` | Red `Command failed: Intentional test exception...` to the sender, plus an error log with the `ExamplePlugin` prefix. |
| **7** | `v11+`: open the Remote Admin command list / `HELP` | `llping`, `llheal`, `llthrow` and the `TEST*` commands appear with their descriptions. |
| **8** | `EVENTBLOCK racmd on`, then `llping` and `TESTMAP` in Remote Admin | Both are blocked (`... is blocked by ExamplePlugin`): commands run after the event. `EVENTBLOCK racmd off` to restore. |

---

## EVENTBLOCK Diagnostic Command Reference

`EVENTBLOCK` is a diagnostic tool provided by `LegacyLab.ExamplePlugin` to toggle event cancellation in real time without recompilation.

### Syntax

```text
EVENTBLOCK <toggle> [on|off]
```
- **Aliases:** `eblock`, `testblock`
- Omitting `[on|off]` inverts the current toggle state.
- Executing `EVENTBLOCK` with no arguments outputs the status of all active blocks.
- Executing `EVENTBLOCK clear` resets all blocks to disabled.

### Available Toggles

| Toggle Identifier | Affected Event(s) & Behavior |
| :--- | :--- |
| `shoot` | Cancels `PlayerShooting`: other players neither see nor hear the shot, no damage and no ammo use. The shooter still sees their own animation (client-side). |
| `reload` | Cancels `PlayerReloadingWeapon`. |
| `use` | Cancels `PlayerUsingItem` (prevents item consumption). |
| `throw` | Cancels `PlayerThrowingItem` (prevents grenade throws). |
| `pickup` | Cancels `PlayerPickingUpItem` (prevents picking up items from floor). |
| `drop` | Cancels `PlayerDroppingItem` (prevents item dropping). |
| `mute` | Cancels `PlayerMuting` (returns rejection message to Remote Admin). |
| `ban` | Cancels `PlayerBanning` (returns rejection message to Remote Admin). |
| `hurt` | Cancels `PlayerHurting` (negates damage). |
| `die` | Cancels `PlayerDying` (keeps player alive). |
| `role` | Cancels `PlayerChangingRole` (prevents role transitions). |
| `escape` | Cancels `PlayerEscaping` (prevents escaping via surface zone). |
| `elevator` | Cancels `InteractingElevator` (locks elevator button presses). |
| `tesla` | Cancels `TriggeringTesla` (prevents Tesla gate activation). |
| `respawn` | Cancels `RespawningTeam` (blocks reinforcement waves). |
| `914` | Cancels SCP-914 activation and upgrade cycles. |
| `cuff` | Cancels `PlayerHandcuffing`. |
| `uncuff` | Cancels manual `PlayerUncuffing`. |
| `ragdoll` | Cancels `PlayerSpawningRagdoll` (no body after death). |
| `grenade` | Cancels `MapEvents.ExplodingGrenade` (what that stops depends on the version, see the Events reference). |
| `flash` | Cancels `PlayerFlashed` for every player (`v11+`). |
| `locker` | Cancels `InteractingLocker`. |
| `generator` | Cancels `InteractingGenerator` (`v8+`). |
| `racmd` | Intercepts all Remote Admin commands (except `EVENTBLOCK` and `REQUEST_DATA`). |
| `exception` | Instructs `ThrowingTestEvents` to throw simulated unhandled exceptions for fault testing. |
| `all` | Toggles all combat, item, role, and map interaction blocks simultaneously. |
