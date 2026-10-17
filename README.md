# MistakenLab

## Architecture & Multi-Version System

MistakenLab uses a unified codebase that targets multiple major versions of SCP: Secret Laboratory using MSBuild conditional properties and C# preprocessor directives (`SERVER_IS_X`).

### How It Works:
- **`MajorVersion`**: Controls which game version the project targets.
- **`deps\v{MajorVersion}\`**: Directory containing game reference assemblies (`Assembly-CSharp.dll`, `UnityEngine.dll`, etc.) for each specific version.
- **`TargetFramework`**:
  - `net35` for older versions using Unity's legacy .NET 3.5 runtime (e.g. v5).
  - `net472` for newer versions using Unity's .NET 4.x runtime (v6, v13, etc.).
- **Preprocessor Directives**: Code differences between game versions are handled cleanly via `#if SERVER_IS_5`, `#elif SERVER_IS_6`, `#elif SERVER_IS_13`, etc.
- **Separate Output Directories**: Artifacts build into `bin\$(Configuration)\v$(MajorVersion)\` (e.g. `bin\Debug\v6\`) so different version builds never overwrite each other.

---

## How to Build

### 1. In Rider / Visual Studio (IDE)
In [`MistakenLab.props`](./MistakenLab.props), set `<MajorVersion>` to the version you are developing against:

```xml
<MajorVersion Condition="$(MajorVersion) == ''">6</MajorVersion>
```

Reload the project/solution in your IDE. Rider will automatically switch dependencies, IntelliSense, and active `#if` blocks.

### 2. From the Command Line (CLI)
Override `MajorVersion` directly using the `-p` parameter:

```powershell
# Build for version 5
dotnet build MistakenLab.API/MistakenLab.API.csproj -p:MajorVersion=5
dotnet build MistakenLab.ExamplePlugin/MistakenLab.ExamplePlugin.csproj -p:MajorVersion=5

# Build for version 6
dotnet build MistakenLab.API/MistakenLab.API.csproj -p:MajorVersion=6
dotnet build MistakenLab.ExamplePlugin/MistakenLab.ExamplePlugin.csproj -p:MajorVersion=6

# Build for version 13
dotnet build MistakenLab.API/MistakenLab.API.csproj -p:MajorVersion=13
dotnet build MistakenLab.ExamplePlugin/MistakenLab.ExamplePlugin.csproj -p:MajorVersion=13
```

---

## Adding Support for a New Major Version (e.g. v7)

Follow these 4 steps whenever adding a new game target:

### 1. Populate Reference Assemblies
Create the directory `deps\v{MajorVersion}\` and copy the game assemblies from `SCPSL_Data\Managed\`:
- `Assembly-CSharp.dll`
- `Assembly-CSharp-firstpass.dll`
- `UnityEngine.dll`
- `UnityEngine.CoreModule.dll`
- `UnityEngine.Networking.dll` (or networking library for that version)

### 2. Register Target in `MistakenLab.props`
Add the target configuration under the other version blocks:

```xml
<PropertyGroup Condition="$(MajorVersion) == '7'">
  <TargetFramework>net472</TargetFramework>
  <DefineConstants>$(DefineConstants);SERVER_IS_7</DefineConstants>
</PropertyGroup>
```

### 3. Whitelist in `Directory.Build.targets`
Update `ValidateGameTarget` to include the new version number in the condition check:

```xml
<Error Condition="'$(MajorVersion)' != '5' And '$(MajorVersion)' != '6' And '$(MajorVersion)' != '7' And '$(MajorVersion)' != '13'"
       Text="Unsupported MajorVersion=$(MajorVersion)." />
```

### 4. Handle Code & Patch Differences
In code, wrap version-specific logic using `#if SERVER_IS_7`. Typical areas that change across game versions:
- Coroutine / initialization method names (e.g. `CharacterClassManager.Init` vs `_Init`).
- `PlayerStats.HitInfo` constructors and fields.
- `QueryProcessor.playerID` (camelCase) vs `PlayerId` (PascalCase).
- Logging methods (`ServerConsole.AddLog`).

---

## Major Version Analysis & Compatibility Checklist

Use this checklist to track analysis and verification across major game versions:

| Version | Target Framework | References (`deps\`) | Build Status | Loader Verified | Events Verified | Notes & Breaking Changes |
| :---: | :---: | :---: | :---: | :---: | :---: |---|
| **v5** (5.1.1) | `net35` | `deps\v5\` | [x] Working | [x] Verified | [x] Verified | Legacy Mono .NET 3.5 runtime, `Init()` Unity coroutine, YamlDotNet fallback required, 3-param `HitInfo`, `QueryProcessor.playerID`. |
| **v6** (6.2.0) | `net472` | `deps\v6\` | [x] Working | [x] Verified | [ ] In progress | Unity Mono upgraded to .NET 4.x, MEC `_Init()` coroutine (`IEnumerator<float>`), 4-param `HitInfo`, `QueryProcessor.PlayerId`. |
| **v7** | `net472` | `deps\v7\` | [ ] Pending | [ ] Pending | [ ] Pending | To be analyzed. |
| **v8** | `net472` | `deps\v8\` | [ ] Pending | [ ] Pending | [ ] Pending | To be analyzed. |
| **v9** | `net472` | `deps\v9\` | [ ] Pending | [ ] Pending | [ ] Pending | To be analyzed. |
| **v10** | `net472` | `deps\v10\` | [ ] Pending | [ ] Pending | [ ] Pending | To be analyzed. |
| **v11** | `net472` | `deps\v11\` | [ ] Pending | [ ] Pending | [ ] Pending | To be analyzed. |
| **v12** | `net472` | `deps\v12\` | [ ] Pending | [ ] Pending | [ ] Pending | To be analyzed. |
| **v13** (13.5.1) | `net472` | `deps\v13\` | [x] Working | [ ] Pending | [ ] Pending | To be analyzed. |
| **v14** | `net472` / `net6.0` | `deps\v14\` | [ ] Pending | [ ] Pending | [ ] Pending | To be analyzed. |
