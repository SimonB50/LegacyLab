# HUD (Hint Framework)

The game shows only **one hint (or broadcast) at a time**, so plugins overwrite each other. `LegacyLab.API.Features.Hud` gives every player a **HUD** that combines elements from all plugins into that single message. How it is drawn depends on `PlayerHud.Mode`:

| Mode | Versions | Behaviour |
| :--- | :--- | :--- |
| `Hint` | v10+ | Full HUD through the hint system: elements are positioned freely (`X`, `Y`, alignment), full TextMeshPro rich text. |
| `Broadcast` | v8–v9 | Drawn in the broadcast area: at most `PlayerHud.BroadcastMaxLines` (3) centered lines, only `<b>`, `<i>`, `<size>`, `<color>` (other tags are stripped). Elements are taken from the top (lowest `Y`); elements with the same `Y` share lines in Left / Center / Right order; `X` and exact positions are ignored. Broadcasts are re-sent only on change (at most every `BroadcastMinUpdateInterval`, 1 s) because the client logs each one to its console. |
| `None` | v5–v7 | Nothing is drawn (the game has no per-player on-screen text); elements can still be managed so plugin code stays version-independent. |

```csharp
using LegacyLab.API.Features.Hud;

// Static element. Elements with the same Id replace each other - prefix ids with your plugin name.
TextHintElement objective = new("Escape the facility") { Id = "MyPlugin.Objective", Y = 150, Alignment = HintAlignment.Left, X = 20 };
player.Hud.Add(objective);
objective.Text = "Find a keycard";        // property changes redraw automatically

// Temporary element: removed after 5 seconds.
player.Hud.Show(new TextHintElement("<color=red>Warhead armed!</color>") { Y = 300, FontSize = 32 }, 5f);

// Per-player text, refreshed every 0.5 s. Return null to hide it for a player.
player.Hud.Add(new DynamicHintElement(p => $"HP: {p.Health:0}", 0.5f) { Id = "MyPlugin.Hp", Y = 1000, VerticalAlign = HintVerticalAlign.Bottom });

// Shown on every player's HUD, including players who join later.
PlayerHud.Global.Add(new TextHintElement("discord.gg/example") { Id = "MyPlugin.Ad", Y = 40, FontSize = 18 });

player.Hud.Remove("MyPlugin.Objective");
player.Hud.Clear();
```

| Concept | Details |
| :--- | :--- |
| **Coordinates** | `Y` from `0` (top) to `1080` (bottom), roughly pixels on a 1080p screen; the game's default hint line sits at `700`. `VerticalAlign` chooses whether `Y` is the element's top, middle or bottom. `Alignment = Left/Right` puts the element at that **screen edge** (using each player's aspect ratio, `Player.AspectRatio`) and `X` is the distance from the edge; for `Center`, `X` shifts the element horizontally. |
| **Elements** | `TextHintElement` (same text for everyone), `DynamicHintElement` (callback per player with `UpdateInterval`), or derive from `HintElement` and override `GetText(Player)`. Rich text is supported; close tags inside the element. |
| **Containers** | `player.Hud` (one player) and `PlayerHud.Global` (everyone) share the same API: `Add`, `Show(element, seconds)`, `Remove(element/id)`, `Get`, `TryGet<T>`, `Contains`, `Clear`. One element may be on several HUDs. |
| **Sending** | Changes are batched per frame and only sent when the combined text changes. Hint mode: at most every `PlayerHud.MinUpdateInterval` (0.1 s), re-sent unchanged every `PlayerHud.KeepAliveInterval` (10 s). Broadcast mode: one 300 s broadcast replacing the client's queue, at most every `BroadcastMinUpdateInterval` (1 s), refreshed every 240 s. |
| **Compatibility** | Messages from the game, other plugins, `Player.ShowHint` and `Player.Broadcast` are merged into the HUD while it has visible elements, and shown natively otherwise. **Hint mode:** text hints are drawn at `PlayerHud.GameHintY`; non-text game hints (e.g. translated item hints) temporarily take over the screen and the HUD is redrawn when they expire. **Broadcast mode:** broadcasts (targeted and global) are queued like on the client and occupy the first lines for their duration; clear requests only clear that queue. Disable with `PlayerHud.InterceptGameMessages = false`. |

**How it works (hint mode):** each line is emitted as `<line-height=0.001><voffset=V>text</voffset>` with `V = 700 - lineBottom`, so lines are positioned absolutely and do not push each other; placeholders at `voffset=±1000` keep the text block (and thus every element) in place whatever else is visible. Line height is `1.117 * fontSize + 1.136`; `Y` maps roughly to pixels on a 1080p screen. Left/right elements are moved from the edge of the centered 1200 px hint area to the screen edge by `X - (aspectRatio * 1080 - 1200) / 2`: a `<pos>` before each left line, and a `<space>` plus a transparent character after each right line (the game's TextMeshPro ignores negative margins and trailing whitespace when right-aligning). The game's TextMeshPro (v10+) rejects `line-height=0` and `voffset=-9999` (both are printed literally) and drops hints with offsets around `9999`, so those values are avoided. The approach is modelled on [HintServiceMeow](https://github.com/MedveMarci/HintServiceMeow) and [RueI](https://github.com/pawslee/RueI).

**Diagnostics:** `PlayerHud.GetDiagnostics()` describes the update loop, last render and last send; `ShowRaw(text, seconds)` and `ShowRawSequence(texts, seconds)` bypass the HUD to test what a client displays (`TESTHUD <id> debug|raw|plain|probe` in the ExamplePlugin).
