# In-Game Testing & Verification

LegacyLab compiles against **10 major game versions (`v5` through `v14`)**, but compile-time success does not guarantee that Harmony runtime patches intercept the exact intended IL offset or that network packets behave identically across all client versions.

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
  - [7. Ragdoll Event (All Versions)](#7-ragdoll-event-all-versions)
  - [8. Grenades & Flashbangs](#8-grenades--flashbangs)
  - [9. Locker & Generator Events](#9-locker--generator-events)
  - [10. Scheduler (Timing)](#10-scheduler-timing)
  - [11. Attribute Commands](#11-attribute-commands)
  - [12. SCP Events & Pocket Dimension](#12-scp-events--pocket-dimension)
  - [13. SCP-079 Events](#13-scp-079-events)
  - [14. SCP Abilities](#14-scp-abilities)
  - [15. Map Lights](#15-map-lights)
  - [16. Artificial Health](#16-artificial-health)
  - [17. Locker, Generator & Ragdoll Wrappers](#17-locker-generator--ragdoll-wrappers)
  - [18. Status Effects](#18-status-effects)
  - [19. Stamina](#19-stamina)
  - [20. Dummies](#20-dummies)
  - [21. Running Commands](#21-running-commands-serverexecutecommand--executeremoteadmincommand)
- [ExamplePlugin Commands](#exampleplugin-commands)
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
| **`v6` / `v7`** | .NET 4.7.2 (`v6`) / .NET 3.5 (`v7`), UNet | First server-authoritative spawnpoint handling (`PlayerSpawning`), legacy handcuff mechanics. |
| **`v8`** | Pre-Mirror transition | Introduction of client console commands (`.cmd`), pre-Mirror Remote Admin command handling. |
| **`v9` / `v10`** | Transition to **Mirror** networking | `CommandProcessor`, network scale synchronization, `CufferId` handcuffs with automatic release logic. |
| **`v11`** | `InventorySystem` overhaul | New inventory architecture, `DisarmedPlayers`, first server-reported spectator targets. |
| **`v13`** *(or `v12`)* | `PlayerRoles` & Modern Engine | Modern role and movement architecture (`PlayerRoleManager`, `FpcExtensionMethods`). |
| **`v14`** | LabApi, wave respawns, firearm modules | Patches that now chain after LabApi events (`IsAllowed`), new Cassie, SCP-914 upgrader, reserved slots on the transport. |

---

## Verification Matrix

**Legend:**
- `✔` Confirmed working on live dedicated server.
- `—` Not applicable / feature not available on that engine version.
- *(empty)* Test pending live confirmation.

| Feature / Event Hook | `v5` | `v6` | `v7` | `v8` | `v9` | `v10` | `v11` | `v12` | `v13` | `v14` |
| :--- | :---: | :---: | :---: | :---: | :---: | :---: | :---: | :---: | :---: | :---: |
| Handler Exception Isolation | ✔ | | | | | | | | | |
| `RemoteAdminCommandExecuting` (Log + Block) | ✔ | | | | | | | | | |
| `ConsoleCommandExecuting` (`lltest`) | ✔ | | | | | | | | | |
| `PlayerConsoleCommandExecuting` (`.lltest`) | — | — | — | | | | | | | |
| `PlayerSpawning` (`SPAWNPOS`) | — | | | | | | | | | |
| `PlayerChangedSpectatedPlayer` / `SpectatedPlayer` | — | — | — | — | — | — | | | | |
| Handcuffs (`PlayerHandcuffing` / `PlayerUncuffing`) | | | | | | | | | | |
| Network hot paths (`TESTNET hide`/`fake*`, optimised) | | | | | | | | | | |
| `PlayerSpawningRagdoll` (`EVENTBLOCK ragdoll`) | | | | | | | | | | |
| `ExplodingGrenade` (`EVENTBLOCK grenade`) | | | | | | | | | | |
| `PlayerFlashed` (`EVENTBLOCK flash`) | — | — | — | — | — | — | | | | |
| `InteractingLocker` (`EVENTBLOCK locker`) | | | | | | | | | | |
| `InteractingGenerator` / `GeneratorActivated` (`EVENTBLOCK generator`) | — | — | — | | | | | | | |
| `Scp049Reviving` (`EVENTBLOCK revive`) | | | | | | | | | | |
| `Scp096Enraging` / `Scp096RageEnded` (`EVENTBLOCK enrage`) | | | | | | | | | | |
| `Scp106Containing` (`EVENTBLOCK contain`) | | | | | | | | — | — | — |
| `EnteringPocketDimension` (`EVENTBLOCK pocket`) | | | | | | | | | | |
| `Escaping`/`FailingEscapePocketDimension` (`pdescape`, `pddeath`) | — | | | | | | | | | |
| `Scp079GainingExperience` / `Scp079GainingLevel` (`079exp`, `079boost`, `079level`) | — | — | — | | | | | | | |
| `Scp079InteractingDoor` / `Scp079LockingDoor` (`079door`, `079lock`) | — | — | — | | | | | | | |
| `Scp079InteractingTesla` / `Scp079InteractingElevator` (`079tesla`, `079elevator`) | — | — | — | | | | | | | |
| `Scp079LockingDown` (`079lockdown`) | — | — | — | | | | | | | |
| `Scp079UsingSpeaker` (`079speaker`) | — | — | — | | | | | — | — | — |
| `Scp106CreatingPortal` (`106portal`) | | | | | | | | — | — | — |
| `Scp106Teleporting` / `Scp106UsingHuntersAtlas` (`106tp`) | — | | | | | | | | | |
| `Scp106Stalking` (`106stalk`) | — | — | — | — | — | — | — | | | |
| `Scp096AddingTarget` / `Charging` / `PryingGate` (`096target`, `096charge`, `096pry`) | — | — | — | — | — | | | | | |
| `Scp173PlacingTantrum` / `UsingBreakneck` / `Blinking` (`173tantrum`, `173breakneck`, `173blink`) | — | — | — | — | — | — | | | | |
| `Scp939PlacingAmnesticCloud` / `Lunging` (`939cloud`, `939lunge`) | — | — | — | — | — | — | — | | | |
| `Scp049UsingSense` / `UsingCall` (`049sense`, `049call`) | — | — | — | — | — | — | — | | | |
| Lights: blackout (`LIGHTS blackout`) | — | — | — | | | | | | | |
| Lights: on/off, intensity, color (`LIGHTS on/off/intensity/color`) | — | — | — | — | — | | | | | |
| Artificial health (`TESTPLAYER <id> ahp`) | — | — | — | — | | | | | | |
| Lockers (`LOCKERS`) | | | | | | | | | | |
| Generators (`GENERATORS`) | — | — | — | | | | | | | |
| Ragdolls (`RAGDOLLS`) | | | | | | | | | | |
| Status effects (`EFFECTS`) | — | — | — | — | | | | | | |
| Stamina (`TESTPLAYER <id> stamina`) | — | — | — | — | — | | | | | |
| Dummies (`DUMMY`) | — | — | — | — | — | — | — | — | | |
| Scheduler (`TIMING`) | | | | | | | | | | |
| `[Command]` attribute commands (`llping`, `llheal`, `.llme`) | | | | | | | | | | |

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
| **3** | Cuffer dies, drops the disarmer or walks away while target is cuffed (`v5`–`v8`: >200 m) | Automatic release triggered: `<Target> is being released (cuffer: <Cuffer>, automatic: True)`. |
| **4** | `v9+`: Force-class the cuffed player (`forceclass <id> <role>`) | Automatic release: `automatic: True`. |
| **5** | `v10+`: Remote Admin `release <id>` | Release with `automatic: False`; blocked while `EVENTBLOCK uncuff on`. |
| **6** | Block cuffing: `EVENTBLOCK cuff on`, then attempt to cuff | Handcuffing is denied. On `v5`–`v8`, the target retains their inventory items rather than dropping them. |
| **7** | Block uncuffing: `EVENTBLOCK uncuff on`, then attempt manual release | Manual release fails (`v5`–`v8`: the rescuer's progress circle keeps refilling, the client retries every cycle). Automatic releases still occur. |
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
| `v12+` | `SyncingPosition` (direct field reads) | ExamplePlugin no longer subscribes to this event; verify with a plugin that uses it. |

---

### 7. Ragdoll Event (All Versions)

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
| **3** | `EVENTBLOCK grenade on`, throw a frag next to another player and a door | No damage; `v7+` doors/windows stay intact. Visuals: still shown on `v5`–`v12` (client-side), none on `v13+`. `v9`–`v10`: the grenade object disappears. |
| **4** | `v11+`: `EVENTBLOCK flash on`, throw a flashbang at another player | Console logs `<nick> is being flashed by <thrower>` and `Blocked flash`; the player is not blinded. |
| **5** | `EVENTBLOCK clear` | Grenades work normally. |

---

### 9. Locker & Generator Events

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

### 12. SCP Events & Pocket Dimension

Needs two players (or one player plus `FORCECLASS` on yourself). Useful roles: `FORCECLASS <id> 5` = SCP-049, `9` = SCP-096, `3` = SCP-106 on `v5`–`v11`; use the RA role list on `v12+`.

| Step | Action | Expected Output |
| :---: | :--- | :--- |
| **1** | As SCP-049, kill a human and revive the body | Console logs `SCP-049 <nick> is reviving <target>.` and the target becomes SCP-049-2. |
| **2** | `EVENTBLOCK revive on`, revive another body | The revive finishes but the player stays dead; console logs `Blocked SCP-049 revive`. |
| **3** | Look at SCP-096's face (`v10+`: until it screams) | Console logs `SCP-096 <nick> is enraging.`; after the rage `SCP-096 <nick> calmed down (rage ended).` |
| **4** | `EVENTBLOCK enrage on`, look at SCP-096 again | SCP-096 stays calm; console logs `Blocked SCP-096 rage` (repeatedly while you keep looking). |
| **5** | As SCP-106, catch a human | Console logs `SCP-106 <nick> is sending <target> to the pocket dimension.` and the target lands in the pocket dimension (`v13+`: on the second hit). |
| **6** | `EVENTBLOCK pocket on`, catch the human again | No damage and no teleport; console logs `Blocked SCP-106 attack`. |
| **7** | `v6+`: in the pocket dimension, walk through exits | Correct exit: `<nick> is escaping the pocket dimension.`; wrong exit: `<nick> took a wrong pocket dimension exit.` |
| **8** | `v6+`: `EVENTBLOCK pdescape on` / `EVENTBLOCK pddeath on`, walk through the exits again | The player stays in the pocket dimension / survives the wrong exit. |
| **9** | `v5`–`v11`: put a human in the lure cage, then press the femur breaker | Console logs `<nick> pressed the femur breaker` and SCP-106 is recontained. |
| **10** | `v5`–`v11`: do this before step 9 (the breaker works once per round): `EVENTBLOCK contain on`, press the femur breaker | Nothing happens; console logs `Blocked SCP-106 recontainment`. |
| **11** | `EVENTBLOCK clear` | Normal behaviour. |

---

### 13. SCP-079 Events

`v8+` only. Become SCP-079 (`FORCECLASS <id> 7` on `v8`–`v11`; the RA role list on `v12+`). Every action is logged as `SCP-079 <nick> is ...`; when blocked, the action does not happen and the energy bar stays the same.

| Step | Action | Expected Output |
| :---: | :--- | :--- |
| **1** | `EVENTBLOCK 079boost on`, then let SCP-079 gain experience (interact with doors, or have a human die nearby) | `is gaining <amount> experience` with 10x the usual amount; soon `is leveling up: 1 -> 2`. |
| **2** | `EVENTBLOCK 079level on`, keep gaining experience | `Blocked SCP-079 level up`; the tier stays and the experience bar stops just below the next tier. `079level off`: next gain levels up. |
| **3** | `EVENTBLOCK 079exp on`, gain experience | `Blocked SCP-079 experience`; the experience bar does not move. |
| **4** | Open/close a door as SCP-079, then `EVENTBLOCK 079door on` and try again | Log `is toggling door <name>`; when blocked the door stays and no energy is spent. |
| **5** | Lock a door with SCP-079's door lock action, then `EVENTBLOCK 079lock on` | Log `is locking door <name>`; when blocked the door stays unlocked. |
| **6** | In a room with a tesla gate (HCZ), trigger it; then `EVENTBLOCK 079tesla on` | Log `is triggering a tesla gate`; when blocked no burst. |
| **7** | Send an elevator; then `EVENTBLOCK 079elevator on` | Log `is sending an elevator`; when blocked it stays. |
| **8** | Lock down a room (a room with doors and a lockdown icon); then `EVENTBLOCK 079lockdown on` (wait for the cooldown) | Log `is locking down room <name>`; when blocked doors stay open and lights do not flicker. |
| **9** | `v8`–`v11`: use the room speaker; then `EVENTBLOCK 079speaker on` | Log `is using the speaker in <room>`; when blocked SCP-079 cannot be heard. |
| **10** | `EVENTBLOCK clear` | Normal behaviour. |

---

### 14. SCP Abilities

Each ability is logged as `SCP-xxx <nick> is ...`; enable the toggle and repeat the action to check that it is blocked (`Blocked ... (EVENTBLOCK active)`). Roles on `v5`–`v11`: `FORCECLASS <id> 3` = SCP-106, `9` = SCP-096, `0` = SCP-173; use the RA role list on `v12+`.

| Step | Versions | Action | Expected when blocked |
| :---: | :---: | :--- | :--- |
| **1** | `v5`–`v11` | SCP-106: create a portal (`106portal`) | The old portal stays (`v6`: points are refunded). |
| **2** | `v6`–`v11` | SCP-106: teleport to the portal (`106tp`) | SCP-106 stays in place. |
| **3** | `v12+` | SCP-106: Hunter's Atlas to a room on the map (`106tp`) | SCP-106 does not submerge. |
| **4** | `v12+` | SCP-106: stalk (`106stalk`) | SCP-106 stays above ground. |
| **5** | `v10+` | Look at SCP-096 (`096target`) | You do not become a target (log repeats while you look); SCP-096 does not enrage because of you. |
| **6** | `v10+` | Enraged SCP-096: charge (`096charge`) | No charge. |
| **7** | `v10+` | Enraged SCP-096: pry a closed gate (`096pry`; `v10`–`v11`: while charging) | The gate stays closed. |
| **8** | `v11+` | SCP-173: tantrum (`173tantrum`) | No tantrum, no cooldown. |
| **9** | `v11+` | SCP-173: Breakneck Speeds (`173breakneck`) | Stays off. |
| **10** | `v11+` | SCP-173: blink (`173blink`) | SCP-173 does not move (the client may snap back). |
| **11** | `v12+` | SCP-939: amnestic cloud (`939cloud`) | No cloud. |
| **12** | `v12+` | SCP-939: lunge at a human (`939lunge`) | Lunge animation, no damage. |
| **13** | `v12+` | SCP-049: Sense on a visible human (`049sense`) / Call (`049call`) | No mark / no call. |
| **14** | all | `EVENTBLOCK clear` | Normal behaviour. |

---

### 15. Map Lights

`LIGHTS` (ExamplePlugin) drives `Room` / `Map` light control. Target: `all` (default), `here` (your room), `lcz`, `hcz`, `ez`, `surface`. `LIGHTS status` shows what the running version supports.

| Step | Versions | Command | Expected |
| :---: | :---: | :--- | :--- |
| **1** | `v8+` | `LIGHTS blackout 15 hcz` | HCZ goes dark for ~15 s (`v8`: 20 s, 10 s steps). |
| **2** | `v9` / `v10+` | `LIGHTS blackout 10` | Whole facility dark for 10 s. |
| **3** | `v10+` | `LIGHTS off here`, then `LIGHTS on here` | Your room stays dark until turned on. Rejoin while off: still dark. |
| **4** | `v10`–`v12` | `LIGHTS intensity 0.3 here`, `LIGHTS intensity 2 here` | Dimmer / brighter. `v10`: rejoin and check that the value is resent. |
| **5** | `v11+` | `LIGHTS color 1 0 0 here`, `LIGHTS color #00FF00 ez` | Red room / green Entrance Zone. |
| **6** | `v11+` | `LIGHTS color 1 1 1 here` vs `LIGHTS color 0.3 0.3 0.3 here` vs `LIGHTS color 2 2 2 here` | Check how the client treats white, grey and values above 1 (brightness). Please report the result, especially on `v13`. |
| **7** | all | `LIGHTS reset` | Original color, intensity 1, lights on. Unsupported versions reply `not supported` and log one warning. |

---

### 16. Artificial Health

`TESTPLAYER <id> ahp ...` (ExamplePlugin). `TESTPLAYER <id>` (info) also shows `AHP=current/max`. `v5`–`v8` reply that AHP does not exist.

| Step | Versions | Action | Expected |
| :---: | :---: | :--- | :--- |
| **1** | `v9+` | `TESTPLAYER <id> ahp 50` | AHP bar shows 50 and slowly decays (`v9`: 0.75/s). |
| **2** | `v9+` | `HURTWITH <id> 20 Falldown` with AHP | Most of the damage (70% by default) is taken from AHP, the rest from HP. |
| **3** | `v9+` | `TESTPLAYER <id> ahp 150 200 0 1` | 150 AHP that does not decay (`v9` still decays) and absorbs the whole hit (efficacy 1). |
| **4** | `v11+` | `TESTPLAYER <id> ahp 40 75 2 0.7 10` | AHP stays at 40 for 10 s, then decays at 2/s. |
| **5** | `v9+` | `TESTPLAYER <id> ahp set 30` | AHP is exactly 30 (replaces everything). |
| **6** | `v9+` | `TESTPLAYER <id> ahp clear` | AHP bar disappears. |
| **7** | `v9`–`v10` | After step 3, use painkillers/adrenaline | The item uses the limit/efficacy set in step 3 (single AHP pool, documented). |

---

### 17. Locker, Generator & Ragdoll Wrappers

Commands from ExamplePlugin; `near` targets act on the object closest to you (within 5 m), so stand next to it.

| Step | Versions | Action | Expected |
| :---: | :---: | :--- | :--- |
| **1** | all | `LOCKERS list` | Lockers with room names and chamber states (`v5`–`v8`: one chamber each). |
| **2** | all | Next to a locker: `LOCKERS open`, then `LOCKERS close` | Doors open/close with sound (`v5`–`v7`: the spot becomes "searched" / searchable again). Items inside become takeable after opening. |
| **3** | `v9+` | `LOCKERS open 0`, `LOCKERS near` | Only chamber 0 opens; `near` shows `[O--...]`. |
| **4** | `v8+` | `GENERATORS list` | 5 generators (`v8`–`v10`) / 3 (`v11+`), states and time left. |
| **5** | `v8+` | Next to a generator: `GENERATORS unlock`, `GENERATORS open` | Door unlocks (no keycard) and opens. |
| **6** | `v8+` | `GENERATORS activate`, then `GENERATORS time 10` | Countdown starts (`v8`–`v10`: tablet appears inside) and finishes in ~10 s with the normal CASSIE message. |
| **7** | `v8+` | `GENERATORS activate 1`, then `GENERATORS stop 1` | Countdown stops (`v8`–`v10`: tablet ejected as a pickup). |
| **8** | `v8+` | `GENERATORS engage all` | All generators engage (`v8`–`v10`: one by one, 3 s apart, CASSIE counts 1/5 … 4/5), SCP-079 recontainment and the overcharge start once, like after the last real generator. |
| **9** | all | Kill a few players (`KILLWITH <id> Falldown`), `RAGDOLLS list` | Bodies with nickname, owner, role and cause (`v9`: nickname only while the owner is online). |
| **10** | all | Next to a body: `RAGDOLLS destroy`; `RAGDOLLS mine`; `RAGDOLLS clear` | The body disappears; `mine` lists your bodies; `clear` removes all. |

---

### 18. Status Effects

Commands from ExamplePlugin; without player ids `EFFECTS` targets you. On `v5`–`v8` it replies that effects do not exist.

| Step | Versions | Action | Expected |
| :---: | :---: | :--- | :--- |
| **1** | `v9+` | `EFFECTS list` | All effects of the version (`v9`: Scp207, Scp268, Corroding, SinkHole). Any marked "not in EffectType" are effects the enum does not cover yet (they still work by class name); note them. |
| **2** | `v9+` | `EFFECTS enable Scp207` | Faster movement, the SCP-207 screen effect; `active` shows `Scp207 x1`. |
| **3** | `v9+` | `EFFECTS enable Invisible` | Others stop seeing you (SCP-268). |
| **4** | `v10+` | `EFFECTS enable Ensnared 5` | You cannot move; after ~5 s it ends by itself, `active` shows the countdown. |
| **5** | `v10+` | `EFFECTS enable Blinded 5`, then `EFFECTS time Blinded 10 add` | The time left grows to ~15 s. |
| **6** | `v11+` | `EFFECTS set MovementBoost 50` | 50% faster movement. |
| **7** | `v9+` | `EFFECTS <id> enable Sinkhole` on another player, then `EFFECTS <id> disable Sinkhole` | The player is slowed, then back to normal. |
| **8** | `v9` | `EFFECTS enable Scp207 10` | Enabled, a one-time warning that durations need `v10+`; the effect stays on. |
| **9** | `v9+` | `EFFECTS clear` | All effects off; `active` shows none. |

---

### 19. Stamina

As a human class (SCPs have no stamina). On `v5`–`v9` the command replies that stamina does not exist.

| Step | Versions | Action | Expected |
| :---: | :---: | :--- | :--- |
| **1** | `v10+` | Sprint a few seconds, then `TESTPLAYER <id> stamina` | Shows the stamina left (below 100%), matching the bar on screen. |
| **2** | `v10+` | `TESTPLAYER <id> stamina 0` | The stamina bar empties at once and you cannot sprint until it regenerates. |
| **3** | `v10+` | `TESTPLAYER <id> stamina 100` | The bar is full again. |
| **4** | `v10+` | `EFFECTS <id> enable Invigorated`, sprint | Stamina does not drop. |
| **5** | `v10+` | `TESTPLAYER <id> info` | `Stamina=…%` is shown. |

---

### 20. Dummies

`v13`+ only for now; other versions reply that dummies are not supported. On `v14` dummies get the game's own dummy user id (`ID_Dummy`) and connection type, so the game also treats them as dummies (dummy badge, RA list). All of them share that user id.

| Step | Action | Expected |
| :---: | :--- | :--- |
| **1** | `DUMMY spawn Bob` | A Tutorial named Bob appears next to you after ~0.5 s; it is in the RA player list and the console logs a player join. Nobody gets kicked after the auth timeout (~30 s). |
| **2** | `DUMMY info <id>` | `IsDummy=True`, a `dummy-N@dummy` user id (`ID_Dummy` on `v14`), full HP. |
| **3** | `DUMMY role <id> ClassD`, shoot it | It takes damage and dies like a player (ragdoll, death event). |
| **4** | `DUMMY spawn Ann NtfCaptain`, `TESTPLAYER <id> god`, `EFFECTS <id> enable Ensnared` | The normal Player API works on the dummy. |
| **5** | Restart the round with dummies alive | No dummy gets an SCP or human role at round start (they stay out of role assignment); they are gone after the restart. |
| **6** | As a spectator, wait for a respawn wave with a dead dummy | The dummy is not respawned. |
| **7** | RA `kick` a dummy; `DUMMY destroy all` | The dummy leaves (console logs a player leaving); the server player count on the server list never included dummies. |

---

### 21. Running Commands (`Server.ExecuteCommand` / `ExecuteRemoteAdminCommand`)

All versions. The command still prints to the server console as usual (except console command results on `v5`–`v7`, which are only returned); `EXEC` also replies with what was collected.

| Step | Action | Expected |
| :---: | :--- | :--- |
| **1** | `EXEC console help` (`v5`–`v8`: `EXEC console seed`) | The reply contains the same text the console shows for that command. |
| **2** | `EXEC console nosuchcommand` | The reply contains the game's "does not exist" message. |
| **3** | `EXEC console lltest abc`, `EXEC console llping` | The `ConsoleCommandExecuting` handler (`lltest`) and the `[Command]` (`llping`, source `ServerConsole`) answer; their responses are returned. |
| **4** | `EXEC ra bc 5 Hello` | Everyone sees the broadcast; the reply is the game's confirmation without the `BC#` prefix. On `v6`–`v7` it must not say the permission is missing. |
| **5** | `EXEC ra llping`, `EXEC ra llthrow` | Plugin Remote Admin commands run as the server (`llping` shows source `RemoteAdmin`, sender: server); `llthrow` returns the error reply instead of crashing. |
| **6** | `EXEC thread console help`, `EXEC thread ra bc 3 Hi` | The output arrives in the server console and in your console a moment later, from the main thread (same thread id as `TIMING thread` reports for main). |
| **7** | `EXEC ra exec console help` | Nested execution: both levels return the help text, nothing is lost or duplicated. |
| **8** | `v5`–`v8`: `EXEC ra request_data player_list` | Not a text reply: an empty result is expected (documented limitation). |

---

## ExamplePlugin Commands

When `LegacyLab.ExamplePlugin.dll` is loaded, the following Remote Admin commands are available for testing. They are registered with the `[Command]` attribute (see [Commands](Commands.md)); only the `GOD` hook uses `Hooks.Register`. The plugin also answers `lltest` in the server console and `.lltest` / `.lltestfail` in a player console (`v8+`).

| Command | Usage | Description |
| :--- | :--- | :--- |
| `TESTPLAYER` | `TESTPLAYER <id> <info\|scale\|hp\|god\|bypass\|noclip\|role\|badge\|nick> [Value]` | Tests `Player` properties, flags, scaling, and roles. |
| `TESTROUND` | `TESTROUND <start\|end\|restart\|lock\|unlock\|llock\|lunlock\|status>` | Tests `Round` state, locks, and controls. |
| `TESTRESPAWN` | `TESTRESPAWN <mtf\|chaos\|time\|status> [seconds]` | Tests `Respawn` wave forcing (`SpawnMtf`, `SpawnChaos`) and timer. |
| `TESTCASSIE` | `TESTCASSIE <say\|glitch\|clear\|status> [words]` | Tests `Cassie` announcements, glitchy phrases, and queue clearing. |
| `TESTELEVATOR` | `TESTELEVATOR <use\|lock\|unlock\|status>` | Tests `Elevator` movement, locking, unlocking, and status across the map. |
| `TESTTESLA` | `TESTTESLA <trigger\|burst\|status>` | Tests `TeslaGate` normal and instant bursts across the map. |
| `TESTWARHEAD` | `TESTWARHEAD <start\|stop\|detonate\|lever\|button\|status>` | Tests `Warhead` countdown, lever, button, and locks. |
| `TESTDECONT` | `TESTDECONT <force\|enable\|disable\|status>` | Tests `Decontamination` timer, phases, and instant disable/force. |
| `TESTINTERCOM` | `TESTINTERCOM <reset\|text\|status> [message]` | Tests `Intercom` speaker state, cooldowns, and custom text. |
| `TEST914` | `TEST914 <status\|start\|knob\|mode\|lock\|unlock\|open\|close\|upgradenow\|tpintake\|tpoutput\|recipe> [arg]` | Tests `Scp914` knob settings, upgrade modes, instant upgrades, door control, chamber teleports, and recipe lookups. |
| `LIGHTS` | `LIGHTS <status\|on\|off\|blackout <s>\|intensity <x>\|color <r> <g> <b>\|color <#hex>\|reset> [all\|here\|lcz\|hcz\|ez\|surface]` | Tests `Room` / `Map` light control (see [Map Lights](#15-map-lights)). |
| `LOCKERS` | `LOCKERS <list\|near\|open [chamber\|all]\|close [chamber\|all]>` | Tests `Locker` on the locker nearest to you (5 m). |
| `GENERATORS` | `GENERATORS <list\|open\|close\|unlock\|lock\|activate\|stop\|engage> [near\|all\|index]`, `GENERATORS time <s> [target]` | Tests `Generator` (`v8+`). |
| `RAGDOLLS` | `RAGDOLLS <list\|near\|destroy\|mine\|clear>` | Tests `Ragdoll` listing, owners and removal. |
| `EFFECTS` | `EFFECTS [ids] <list\|active\|enable <effect> [s] [add]\|set <effect> <intensity> [s]\|time <effect> <s> [add]\|disable <effect>\|clear>` | Tests status effects (`v9+`); without ids it targets you. |
| `EXEC` | `EXEC <console\|ra\|thread <console\|ra>> <command>` | Tests `Server.ExecuteCommand` / `ExecuteRemoteAdminCommand` (all versions). |
| `DUMMY` | `DUMMY <spawn [nick] [role]\|list\|destroy <id\|all>\|role <id\|all> <role>\|bring <id\|all>\|info <id>>` | Tests dummies (`v13+`). |
| `TESTDOORS` | `TESTDOORS <open\|close\|lock\|unlock\|count>` | Tests `Door` wrapper queries and actions across the map. |
| `INV` | `INV <id> <list\|give\|mag\|mods\|clear\|drop\|loadout>` | Tests `Player` inventory management, ammo, attachments, and `Item` wrappers. |
| `PICKUP` | `PICKUP [id] <count\|spawn\|scale\|clear>` | Tests `Pickup` spawning, clearing, and scaling. |
| `NOTIFY` / `PBC` | `NOTIFY <Hint\|BC\|Console\|Clear> <Message> <Time>` | Tests global (`NOTIFY`) and per-player (`PBC`) Broadcasts, Hints, and Console messages. |
| `KILLWITH` / `HURTWITH` | `KILLWITH <id> [DamageType\|CustomReason]` | Tests `Player.Kill` and `Player.Hurt` with `DamageType` or custom reasons. |
| `TESTMUTE` | `TESTMUTE <id> <status\|mute\|unmute\|imute\|iunmute> [temp\|persistent]` | Tests normal and intercom mutes across all versions. |
| `TESTMAP` | `TESTMAP <seed\|rooms\|clearpickups\|clearragdolls\|status>` | Tests `Map` seed, room count, and world cleanup (`ClearPickups`, `ClearRagdolls`). |
| `TESTROOM` | `TESTROOM <list\|tp <RoomType>\|info [%player%]\|relpos [%player%]>` | Tests `Room` queries, teleports, and `RelativePosition` local-to-world transformations. |
| `TESTNET` | `TESTNET <id> <hide\|show\|fakeapp\|fakenick\|fakebadge\|fakescale\|ghostpickup\|fakedoor\|resync> [Args]` | Tests per-observer visibility (`HideFrom`/`ShowTo`), appearance/nickname/badge/scale/door desync, ghost pickups (`Pickup.SpawnFor`) and resync. |
| `PERMS` | `PERMS <reload\|groups\|group [id]\|check <id> <node>>` | *(Built into the API.)* Reloads `permissions.yml` and inspects player groups and permissions. Requires `legacylab.permissions`. |
| `TESTHUD` | `TESTHUD <id> <demo\|text\|timed\|dynamic\|global\|gamehint\|remove\|clear\|status> [Text]` | Tests the HUD hint framework: positioned, timed, dynamic and global elements, and merging of plain hints. Requires `exampleplugin.hud`. |
| `EVENTBLOCK` | `EVENTBLOCK <status\|shoot\|reload\|pickup\|drop\|use\|throw\|mute\|hurt\|die\|role\|escape\|elevator\|tesla\|respawn\|914\|ban\|cuff\|uncuff\|ragdoll\|grenade\|flash\|locker\|generator\|racmd\|exception\|all\|clear> [on\|off]` | Toggles cancellation of player, combat, role, item, handcuff, elevator, tesla, respawn, SCP-914, ban and Remote Admin command events; `exception` makes a test handler throw. See the [EVENTBLOCK reference](#eventblock-diagnostic-command-reference). |
| `SPAWNPOS` | `SPAWNPOS <id\|clear>` | Moves every spawn to the player's current position (`PlayerSpawning`, v6+). |
| `SPECTATORS` | `SPECTATORS` | Lists dead players and whom they spectate (`Player.SpectatedPlayer`, v11+). |
| `CUFFS` | `CUFFS` | Lists handcuffed players and their cuffers (`Player.Cuffer`). |
| `TIMING` | `TIMING <delay [sec]\|repeat [interval] [count]\|countdown [n]\|thread\|throw\|restart\|status\|cancel>` | Tests the `Timing` scheduler: delayed, periodic and coroutine tasks, cross-thread scheduling, exception isolation and round-restart cancellation. |
| `llping` / `llheal` / `.llme` / `llthrow` | `llping` (any source), `llheal <players>` (RA/console, permission `exampleplugin.heal`), `.llme` (player console), `llthrow` | `[Command]` attribute examples: sources, permissions, aliases (`llhp`), instance state, exception handling. |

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
| `use` | Cancels `PlayerUsingItem` (prevents item consumption) and `PlayerUsingCoin` (no coin flip, `v11+`). |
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
| `revive` | Cancels `ScpEvents.Scp049Reviving`. |
| `enrage` | Cancels `ScpEvents.Scp096Enraging`. |
| `contain` | Cancels `ScpEvents.Scp106Containing` (`v5`–`v11`). |
| `pocket` | Cancels `EnteringPocketDimension` (SCP-106's attack). |
| `pdescape` | Cancels `EscapingPocketDimension` (`v6+`). |
| `pddeath` | Cancels `FailingEscapePocketDimension` (`v6+`). |
| `079exp` | Cancels `ScpEvents.Scp079GainingExperience` (`v8+`). |
| `079boost` | Not a block: multiplies SCP-079's experience gains by 10 (tests the writable `Amount`). |
| `079level` | Cancels `ScpEvents.Scp079GainingLevel` (`v8+`). |
| `079door` | Cancels `ScpEvents.Scp079InteractingDoor` (`v8+`). |
| `079lock` | Cancels `ScpEvents.Scp079LockingDoor` (`v8+`). |
| `079tesla` | Cancels `ScpEvents.Scp079InteractingTesla` (`v8+`). |
| `079elevator` | Cancels `ScpEvents.Scp079InteractingElevator` (`v8+`). |
| `079lockdown` | Cancels `ScpEvents.Scp079LockingDown` (`v8+`). |
| `079speaker` | Cancels `ScpEvents.Scp079UsingSpeaker` (`v8`–`v11`). |
| `106portal` | Cancels `Scp106CreatingPortal` (`v5`–`v11`). |
| `106tp` | Cancels `Scp106Teleporting` (`v6`–`v11`) and `Scp106UsingHuntersAtlas` (`v12+`). |
| `106stalk` | Cancels `Scp106Stalking` (`v12+`). |
| `096target` / `096charge` / `096pry` | Cancel `Scp096AddingTarget` / `Scp096Charging` / `Scp096PryingGate` (`v10+`). |
| `173tantrum` / `173breakneck` / `173blink` | Cancel `Scp173PlacingTantrum` / `Scp173UsingBreakneck` / `Scp173Blinking` (`v11+`). |
| `939cloud` / `939lunge` | Cancel `Scp939PlacingAmnesticCloud` / `Scp939Lunging` (`v12+`). |
| `049sense` / `049call` | Cancel `Scp049UsingSense` / `Scp049UsingCall` (`v12+`). |
| `racmd` | Intercepts all Remote Admin commands (except `EVENTBLOCK` and `REQUEST_DATA`). |
| `exception` | Instructs `ThrowingTestEvents` to throw simulated unhandled exceptions for fault testing. |
| `all` | Toggles all combat, item, role, and map interaction blocks simultaneously. |
