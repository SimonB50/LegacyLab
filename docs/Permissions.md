# Permissions

SCP:SL has no per-command permissions on **v5** (Remote Admin access is all-or-nothing), and plugin commands are not covered by the game's `PlayerPermissions` on any version. `LegacyLab.API.Features.Permissions` adds one permission system that works the same on every supported version (`v5`–`v14`), configured in `%AppData%/LegacyLab/global/permissions.yml` (created with comments on first start):

```yaml
default_group: default
remote_admin_group: admin        # players logged in to RA (the only option on v5)

members:
  76561198000000000@steam: owner # bare SteamID64 values also match on old versions

groups:
  default:
    permissions: []
  admin:
    inherits: [default]
    permissions:
      - legacylab.*
      - -legacylab.permissions   # "-" denies
  owner:
    inherits: [admin]
    permissions: ['*']
```

- **Group resolution:** a registered `IPermissionProvider` naming a group → `members` → the player's Remote Admin group (v6+: the `config_remoteadmin` key, or the name given to `RemoteAdminGroups.Create`, when a group with the same name exists) → `remote_admin_group` for players with RA access → `default_group`.
- **Extra sources:** `Permissions.RegisterProvider(provider)` adds a source next to the file (e.g. ranks from a database). `IPermissionProvider.HasPermission(player, node)` returns `true`/`false` to decide or `null` to defer; `GetGroupName(player)` returns a `permissions.yml` group or `null`. Providers are asked newest first, survive `PERMS reload`, and are removed with `UnregisterProvider`.
- **Nodes:** `myplugin.kick`; `myplugin.*` matches the node and everything below it; `*` matches all; a leading `-` denies. Inherited entries come first and the last matching entry wins. The server console has every permission.
- **API:** `player.HasPermission("myplugin.kick")`, `player.PermissionGroup`, `player.RemoteAdminGroup`, `player.HasRemoteAdminAccess`, `Permissions.Has(player, node)`, `Permissions.Reload()`.
- **Commands:** set `Permission` on a `[Command]` (see [Commands](Commands.md)) or pass `permission:` to `Hooks.Register(...)`; senders without it are refused before your handler runs. `PERMS <reload|groups|group [id]|check <id> <node>>` manages the file (requires `legacylab.permissions`).
- The file is read with the same `Yaml` serializer as plugin configs (see [Configs & YAML](GettingStarted.md#configs--yaml)).
