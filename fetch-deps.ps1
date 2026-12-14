<#
.SYNOPSIS
    Fetches the SCP: Secret Laboratory assemblies that LegacyLab compiles against into deps/v{N}.

.DESCRIPTION
    The game assemblies are not stored in the repository. deps.json lists, for every supported
    game version, the Steam app, depot and manifest it comes from and the SHA-256 of every DLL
    the build needs. This script fills deps/v{N} from one of two sources:

    - Steam (default): downloads the listed manifests with DepotDownloader. Only the needed DLLs
      are downloaded. Requires a Steam account that has the game in its library and a mobile
      authenticator, given through environment variables:
          STEAM_USERNAME        account name
          STEAM_PASSWORD        password
          STEAM_SHARED_SECRET   the authenticator's shared_secret (base64), used to generate
                                Steam Guard codes
      The account logs in once per run; later versions reuse the token DepotDownloader stores
      (-remember-password, in .NET isolated storage of the user running it).

    - A local game install (-GamePath): copies the DLLs of one version from an existing install,
      for example your own server or client.

    Every file is checked against its SHA-256 from deps.json before it is placed in deps/v{N}.
    Versions whose files are already present with the right hashes are skipped.

.PARAMETER Versions
    Game versions to fetch, for example -Versions 13,14. Defaults to every version in deps.json.

.PARAMETER GamePath
    Copy from a local install instead of Steam: the game folder (containing SCPSL_Data) or its
    SCPSL_Data/Managed folder. Requires exactly one version in -Versions.

.PARAMETER NoVerify
    With -GamePath: copy even when the hashes do not match deps.json (for example a newer patch
    of the same major version). The build may then differ from CI.

.PARAMETER Force
    Fetch again even when deps/v{N} already matches deps.json.

.EXAMPLE
    .\fetch-deps.ps1

.EXAMPLE
    .\fetch-deps.ps1 -Versions 14 -GamePath 'C:\SteamLibrary\steamapps\common\SCP Secret Laboratory Dedicated Server'
#>
[CmdletBinding()]
param(
    [int[]]$Versions,

    [string]$GamePath,

    [switch]$NoVerify,

    [switch]$Force
)

$ErrorActionPreference = 'Stop'
$ProgressPreference = 'SilentlyContinue'

[Console]::OutputEncoding = [System.Text.UTF8Encoding]::new($false)
$OutputEncoding = [Console]::OutputEncoding

$repoRoot = $PSScriptRoot
$depsRoot = Join-Path $repoRoot 'deps'
$toolsRoot = Join-Path $repoRoot '.tools'
$config = Get-Content -LiteralPath (Join-Path $repoRoot 'deps.json') -Raw | ConvertFrom-Json
$managedPath = 'SCPSL_Data/Managed'
$isGitHubActions = $env:GITHUB_ACTIONS -eq 'true'

function Write-Failure
{
    param([string]$Message)

    if ($isGitHubActions)
    {
        Write-Host "::error::$Message"
    }
    else
    {
        Write-Host $Message -ForegroundColor Red
    }
}

function Get-VersionEntry
{
    param([int]$Version)

    $property = $config.versions.PSObject.Properties | Where-Object { $_.Name -eq "$Version" }

    if (-not $property)
    {
        throw "deps.json has no entry for v$Version."
    }

    return $property.Value
}

function Get-ExpectedFiles
{
    param($Entry)

    return @($Entry.files.PSObject.Properties | ForEach-Object {
        [pscustomobject]@{ Name = $_.Name; Sha256 = $_.Value.ToLowerInvariant() }
    })
}

function Get-Sha256
{
    param([string]$Path)

    return (Get-FileHash -LiteralPath $Path -Algorithm SHA256).Hash.ToLowerInvariant()
}

# Returns the problems with deps/v{N}: missing files and hash mismatches. Empty when it is complete.
function Test-VersionDeps
{
    param([int]$Version)

    $directory = Join-Path $depsRoot "v$Version"
    $problems = New-Object System.Collections.Generic.List[string]

    foreach ($file in Get-ExpectedFiles (Get-VersionEntry $Version))
    {
        $path = Join-Path $directory $file.Name

        if (-not (Test-Path -LiteralPath $path))
        {
            $problems.Add("$($file.Name) is missing")
        }
        elseif ((Get-Sha256 $path) -ne $file.Sha256)
        {
            $problems.Add("$($file.Name) has the wrong hash")
        }
    }

    return ,$problems
}

# Checks every expected DLL in $SourceDirectory and only then copies them to deps/v{N}.
function Install-VersionDeps
{
    param(
        [int]$Version,
        [string]$SourceDirectory,
        [bool]$Verify = $true
    )

    $files = Get-ExpectedFiles (Get-VersionEntry $Version)
    $problems = New-Object System.Collections.Generic.List[string]

    foreach ($file in $files)
    {
        $path = Join-Path $SourceDirectory $file.Name

        if (-not (Test-Path -LiteralPath $path))
        {
            $problems.Add("$($file.Name) was not found in $SourceDirectory")
            continue
        }

        $actual = Get-Sha256 $path

        if ($actual -ne $file.Sha256)
        {
            $message = "$($file.Name): expected SHA-256 $($file.Sha256), got $actual"

            if ($Verify)
            {
                $problems.Add($message)
            }
            else
            {
                Write-Warning $message
            }
        }
    }

    if ($problems.Count -gt 0)
    {
        throw "v${Version}: $($problems -join '; ')"
    }

    $target = Join-Path $depsRoot "v$Version"
    New-Item -ItemType Directory -Force -Path $target | Out-Null

    foreach ($file in $files)
    {
        Copy-Item -LiteralPath (Join-Path $SourceDirectory $file.Name) -Destination $target -Force
    }

    Write-Host "  v${Version}: $($files.Count) files in deps/v$Version" -ForegroundColor Green
}

# Steam Guard code from the authenticator's shared_secret: RFC 6238 TOTP (HMAC-SHA1, 30 s steps)
# rendered as 5 characters of Steam's alphabet instead of decimal digits.
function New-SteamGuardCode
{
    param(
        [string]$SharedSecret,
        [long]$UnixTime = [DateTimeOffset]::UtcNow.ToUnixTimeSeconds()
    )

    $alphabet = '23456789BCDFGHJKMNPQRTVWXY'
    $counter = [BitConverter]::GetBytes([long][Math]::Floor($UnixTime / 30))

    if ([BitConverter]::IsLittleEndian)
    {
        [Array]::Reverse($counter)
    }

    $hmac = [System.Security.Cryptography.HMACSHA1]::new([Convert]::FromBase64String($SharedSecret))

    try
    {
        $hash = $hmac.ComputeHash($counter)
    }
    finally
    {
        $hmac.Dispose()
    }

    $offset = $hash[19] -band 0x0F
    [long]$value = (([long]$hash[$offset] -band 0x7F) -shl 24) -bor
        ([long]$hash[$offset + 1] -shl 16) -bor
        ([long]$hash[$offset + 2] -shl 8) -bor
        [long]$hash[$offset + 3]

    $code = ''
    for ($i = 0; $i -lt 5; $i++)
    {
        [int]$index = $value % $alphabet.Length
        $code += $alphabet[$index]
        $value = ($value - $index) / $alphabet.Length
    }

    return $code
}

# A code that stays valid long enough for DepotDownloader to start and log in.
function Get-FreshSteamGuardCode
{
    param([string]$SharedSecret)

    $remaining = 30 - ([DateTimeOffset]::UtcNow.ToUnixTimeSeconds() % 30)

    if ($remaining -lt 15)
    {
        Start-Sleep -Seconds ($remaining + 1)
    }

    $code = New-SteamGuardCode -SharedSecret $SharedSecret

    if ($isGitHubActions)
    {
        Write-Host "::add-mask::$code"
    }

    return $code
}

function Get-DepotDownloader
{
    $version = $config.depotDownloader.version
    $expectedSha256 = $config.depotDownloader.sha256
    $directory = Join-Path $toolsRoot "DepotDownloader-$version"
    $dll = Join-Path $directory 'DepotDownloader.dll'

    if (Test-Path -LiteralPath $dll)
    {
        return $dll
    }

    $url = "https://github.com/SteamRE/DepotDownloader/releases/download/DepotDownloader_$version/DepotDownloader-framework.zip"
    $zip = Join-Path ([System.IO.Path]::GetTempPath()) "DepotDownloader-$version-$([guid]::NewGuid().ToString('N')).zip"

    Write-Host "Downloading DepotDownloader $version"

    try
    {
        Invoke-WebRequest -Uri $url -OutFile $zip -UseBasicParsing
        $actual = Get-Sha256 $zip

        if ($expectedSha256)
        {
            if ($actual -ne $expectedSha256.ToLowerInvariant())
            {
                throw "DepotDownloader-framework.zip: expected SHA-256 $expectedSha256, got $actual."
            }
        }
        else
        {
            Write-Warning "deps.json pins no SHA-256 for DepotDownloader; the downloaded zip has $actual."
        }

        New-Item -ItemType Directory -Force -Path $directory | Out-Null
        Expand-Archive -LiteralPath $zip -DestinationPath $directory -Force
    }
    finally
    {
        Remove-Item -LiteralPath $zip -Force -ErrorAction SilentlyContinue
    }

    if (-not (Test-Path -LiteralPath $dll))
    {
        throw "DepotDownloader.dll was not found in $url."
    }

    return $dll
}

# Downloads the DLLs of one version into $Directory. Returns DepotDownloader's exit code.
function Invoke-DepotDownload
{
    param(
        [string]$DepotDownloader,
        $Entry,
        [string]$Directory,
        [string]$FileList,
        [string]$Username,
        [string]$Password,
        [string]$SharedSecret
    )

    $arguments = @(
        $DepotDownloader,
        '-app', $Entry.app,
        '-depot', $Entry.depot,
        '-manifest', "$($Entry.manifest)",
        '-filelist', $FileList,
        '-dir', $Directory,
        '-username', $Username,
        '-remember-password',
        '-no-mobile'
    )

    # Windows PowerShell turns redirected stderr lines into errors, which 'Stop' would make fatal.
    $ErrorActionPreference = 'Continue'

    # DepotDownloader reads the password and then the Steam Guard code from stdin. Both are sent every
    # time: when it already has a login token from an earlier version it reads neither. -no-mobile makes
    # it ask for a code instead of waiting for approval in the Steam app, which would hang.
    @($Password, (Get-FreshSteamGuardCode -SharedSecret $SharedSecret)) | & dotnet @arguments 2>&1 | ForEach-Object { Write-Host "    $_" }

    return $LASTEXITCODE
}

if (-not $GamePath -and $NoVerify)
{
    throw '-NoVerify only applies with -GamePath.'
}

$allVersions = @($config.versions.PSObject.Properties | ForEach-Object { [int]$_.Name } | Sort-Object)

if (-not $Versions -or $Versions.Count -eq 0)
{
    $Versions = $allVersions
}

$Versions = @($Versions | Sort-Object -Unique)

foreach ($version in $Versions)
{
    Get-VersionEntry $version | Out-Null
}

if ($GamePath)
{
    if ($Versions.Count -ne 1)
    {
        throw '-GamePath copies one game version: pass it with -Versions <N>.'
    }

    $source = $GamePath
    $nested = Join-Path $GamePath $managedPath

    if (Test-Path -LiteralPath $nested)
    {
        $source = $nested
    }

    Write-Host "Copying v$($Versions[0]) from $source"

    try
    {
        Install-VersionDeps -Version $Versions[0] -SourceDirectory $source -Verify (-not $NoVerify)
    }
    catch
    {
        Write-Failure $_.Exception.Message
        exit 1
    }

    exit 0
}

$pending = @($Versions | Where-Object { $Force -or (Test-VersionDeps $_).Count -gt 0 })

foreach ($version in $Versions)
{
    if ($pending -notcontains $version)
    {
        Write-Host "  v${version}: up to date"
    }
}

if ($pending.Count -eq 0)
{
    exit 0
}

$unpinned = @($pending | Where-Object { $entry = Get-VersionEntry $_; -not $entry.app -or -not $entry.depot -or -not $entry.manifest })

# Manifest ids are 64-bit and lose precision as JSON numbers, so deps.json keeps them as strings.
$unquoted = @($pending | Where-Object { $manifest = (Get-VersionEntry $_).manifest; $manifest -and $manifest -isnot [string] })

if ($unquoted.Count -gt 0)
{
    Write-Failure "deps.json: write the manifest id of $(($unquoted | ForEach-Object { "v$_" }) -join ', ') as a string, in quotes."
    exit 1
}

if ($unpinned.Count -gt 0)
{
    Write-Failure "deps.json has no Steam app/depot/manifest for: $(($unpinned | ForEach-Object { "v$_" }) -join ', '). Fill them in, or copy from a game install with -GamePath."
    exit 1
}

$username = $env:STEAM_USERNAME
$password = $env:STEAM_PASSWORD
$sharedSecret = $env:STEAM_SHARED_SECRET

if (-not $username -or -not $password -or -not $sharedSecret)
{
    Write-Failure 'Set STEAM_USERNAME, STEAM_PASSWORD and STEAM_SHARED_SECRET to download from Steam, or copy from a game install with -GamePath.'
    exit 1
}

if (-not (Get-Command dotnet -ErrorAction SilentlyContinue))
{
    Write-Failure 'dotnet was not found on PATH (DepotDownloader needs the .NET 9 runtime or newer).'
    exit 1
}

$depotDownloader = Get-DepotDownloader
$workRoot = Join-Path ([System.IO.Path]::GetTempPath()) "legacylab-deps-$([guid]::NewGuid().ToString('N'))"
$failed = New-Object System.Collections.Generic.List[int]

New-Item -ItemType Directory -Force -Path $workRoot | Out-Null

try
{
    foreach ($version in $pending)
    {
        $entry = Get-VersionEntry $version
        $downloadDirectory = Join-Path $workRoot "v$version"
        $fileList = Join-Path $workRoot "v$version.txt"

        Write-Host "  v${version}: app $($entry.app), depot $($entry.depot), manifest $($entry.manifest)" -ForegroundColor Cyan

        $lines = Get-ExpectedFiles $entry | ForEach-Object { "$managedPath/$($_.Name)" }
        [System.IO.File]::WriteAllLines($fileList, [string[]]$lines)

        $installed = $false

        # A second attempt covers a Steam Guard code that expired or was already used; it waits for a new one.
        for ($attempt = 1; $attempt -le 2 -and -not $installed; $attempt++)
        {
            if ($attempt -gt 1)
            {
                $wait = 31 - ([DateTimeOffset]::UtcNow.ToUnixTimeSeconds() % 30)
                Write-Host "    Retrying in $wait s with a new Steam Guard code"
                Start-Sleep -Seconds $wait
            }

            $exitCode = Invoke-DepotDownload -DepotDownloader $depotDownloader -Entry $entry -Directory $downloadDirectory -FileList $fileList -Username $username -Password $password -SharedSecret $sharedSecret

            if ($exitCode -ne 0)
            {
                Write-Host "    DepotDownloader exited with code $exitCode" -ForegroundColor Yellow
                continue
            }

            try
            {
                Install-VersionDeps -Version $version -SourceDirectory (Join-Path $downloadDirectory $managedPath)
                $installed = $true
            }
            catch
            {
                # Wrong files will not change on a retry.
                Write-Failure $_.Exception.Message
                break
            }
        }

        if (-not $installed)
        {
            $failed.Add($version)
        }
    }
}
finally
{
    Remove-Item -LiteralPath $workRoot -Recurse -Force -ErrorAction SilentlyContinue
}

if ($failed.Count -gt 0)
{
    Write-Failure "Could not fetch: $(($failed | ForEach-Object { "v$_" }) -join ', ')"
    exit 1
}

Write-Host 'All game assemblies are in place.' -ForegroundColor Green
exit 0
