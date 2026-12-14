# Game Builds

Each LegacyLab build targets one SCP: Secret Laboratory release per major version (`v5`–`v14`). Steam keeps every old release as a *depot manifest*, so the exact build can still be downloaded. This page lists those manifests: for players and server owners who need a client or server that matches their LegacyLab build, and for developers who need to know what LegacyLab compiles against.

| Steam app | App id | Depot |
| :--- | :---: | :--- |
| SCP: Secret Laboratory (client) | `700330` | `700331` |
| SCP: Secret Laboratory Dedicated Server | `996560` | `996561` (Windows), `996562` (Linux) |

---

## For Players and Server Owners

The server, the players' clients and the LegacyLab build must all be on the same game version. The patched `Assembly-CSharp.dll` in a release zip is built from the version below; for another minor release of the same major version, patch the server's own assembly with the Patcher (see [Getting Started](GettingStarted.md#1-install-the-patched-server-assembly)).

| Major | Game version | Client (depot `700331`) | Server, Windows (depot `996561`) | Server, Linux (depot `996562`) |
| :---: | :---: | :--- | :--- | :--- |
| **v5** | 5.1.1 | `7960107926416647076` | – | – |
| **v6** | 6.2.0 | `6705444165996262589` | – | – |
| **v7** | 7.4.0 | `5653396476121600928` | – | – |
| **v8** | 8.0.1 | `8083032121875433812` | `6342771969830605814` | `1880966763118532179` |
| **v9** | 9.1.3 | `8921359437193746517` | `99388947414185048` | `2534420907386088267` |
| **v10** | 10.2.2 | `3393104784197312079` | `1788586879501809405` | `5184266487251056232` |
| **v11** | 11.2.1 | `8138522043238467826` | `2966125571119585131` | `3109779163988148997` |
| **v12** | 12.0.2 | `8166678687184394276` | `3445036804950868429` | `5598113662055478302` |
| **v13** | 13.5.1 | `8324447856335036777` | `7087927181256981069` | `4885733407128884038` |
| **v14** | 14.2.9 | `8298777295189492120` | `4793666700579664613` | `7659625077094485178` |

No dedicated server build is listed for `v5`–`v7`.

### Downloading a Client Build

The client can be downloaded through the Steam client itself. The game is free, so it only has to be in your library.

1. Open the Steam console: run `steam://open/console` (Win + R on Windows, or paste it in a browser).
2. Enter `download_depot 700330 700331 <manifest>`, for example for `v13`:

   ```text
   download_depot 700330 700331 8324447856335036777
   ```

3. When it finishes, Steam prints the folder it downloaded to (`steamapps/content/app_700330/depot_700331`). Move that folder somewhere else before downloading another build, and start the game with `SCPSL.exe` from there. Steam does not update this copy.

### Downloading a Server Build

Old manifests can only be downloaded by a logged-in Steam account. Use [DepotDownloader](https://github.com/SteamRE/DepotDownloader) or SteamCMD with your own account:

```text
DepotDownloader -app 996560 -depot 996562 -manifest 4885733407128884038 -username <account> -dir scpsl-server-13.5.1
```

```text
steamcmd +login <account> +download_depot 996560 996562 4885733407128884038 +quit
```

Pick the depot for the server's operating system (`996561` Windows, `996562` Linux). For `v5`–`v7`, which have no dedicated server build here, use the client build.

---

## For Developers

LegacyLab compiles against the game assemblies in `deps/v{N}`, which are not in the repository. [`deps.json`](https://github.com/SimonB50/LegacyLab/blob/master/deps.json) lists where each version comes from and the SHA-256 of every DLL; `fetch-deps.ps1` downloads them from Steam or copies them from a local install and checks every hash (see *Game Assemblies* in the repository's `README.md`).

| Major | Game version | App | Depot | Manifest | Source |
| :---: | :---: | :---: | :---: | :--- | :--- |
| **v5** | 5.1.1 | `700330` | `700331` | `7960107926416647076` | Client |
| **v6** | 6.2.0 | `700330` | `700331` | `6705444165996262589` | Client |
| **v7** | 7.4.0 | `700330` | `700331` | `5653396476121600928` | Client |
| **v8** | 8.0.1 | `700330` | `700331` | `8083032121875433812` | Client (the 8.0.1 server build has a different `Assembly-CSharp.dll`) |
| **v9** | 9.1.3 | `996560` | `996561` | `99388947414185048` | Dedicated server, Windows |
| **v10** | 10.2.2 | `996560` | `996561` | `1788586879501809405` | Dedicated server, Windows |
| **v11** | 11.2.1 | `996560` | `996561` | `2966125571119585131` | Dedicated server, Windows |
| **v12** | 12.0.2 | `996560` | `996561` | `3445036804950868429` | Dedicated server, Windows |
| **v13** | 13.5.1 | `996560` | `996561` | `7087927181256981069` | Dedicated server, Windows |
| **v14** | 14.2.9 | `996560` | `996561` | `4793666700579664613` | Dedicated server, Windows |

To move a major version to a newer game release:

1. Update its `manifest` (a string: the ids are 64-bit) and `gameVersion` in `deps.json`.
2. Replace its `files` hashes with the SHA-256 of the new DLLs (`Get-FileHash -Algorithm SHA256`). The CI cache is keyed on `deps.json`, so the next run downloads the new build.
3. Update both tables on this page and the version in [Version Support](VersionSupport.md#game-versions).
