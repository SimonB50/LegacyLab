<#
.SYNOPSIS
    Builds every supported SCP: Secret Laboratory version.

.DESCRIPTION
    Discovers the supported MajorVersion values from MistakenLab.props and builds
    the whole MistakenLab solution for each one: Patcher, API, ExamplePlugin and
    Bootstrap. Projects are built in dependency order because Bootstrap injects
    itself through the already-built Patcher after compiling. Failures are
    collected so that one broken version does not stop the remaining builds.

    The API, Bootstrap and ExamplePlugin obj directories are cleared before each
    version. This prevents stale restore/compile state from leaking between
    versions with different target frameworks (for example net35 to net472).

.PARAMETER Configuration
    Build configuration. Defaults to Debug.

.PARAMETER Versions
    Optional version override, for example: -Versions 11,12

.PARAMETER SkipExample
    Build only Patcher, API and Bootstrap.

.PARAMETER Pack
    Pack MistakenLab.API (for each built version) and MistakenLab.Template to local NuGet repo.

.PARAMETER PackageOutput
    Output folder for generated NuGet packages. Defaults to ~/.nuget/local-packages.

.EXAMPLE
    .\build.ps1

.EXAMPLE
    .\build.ps1 -Configuration Release -Versions 11,12

.EXAMPLE
    .\build.ps1 -Pack
#>
[CmdletBinding()]
param(
    [ValidateSet('Debug', 'Release', 'Programs')]
    [string]$Configuration = 'Debug',

    [int[]]$Versions,

    [switch]$SkipExample,

    [switch]$Pack,

    [string]$PackageOutput = "$([System.Environment]::GetFolderPath('UserProfile'))\.nuget\local-packages"
)

$ErrorActionPreference = 'Stop'

[Console]::OutputEncoding = [System.Text.UTF8Encoding]::new($false)
$OutputEncoding = [Console]::OutputEncoding

$repoRoot = $PSScriptRoot
$solutionDirectory = $repoRoot + [System.IO.Path]::DirectorySeparatorChar
$propsPath = Join-Path $repoRoot 'MistakenLab.props'
$patcherProject = Join-Path $repoRoot 'MistakenLab.Patcher\MistakenLab.Patcher.csproj'
$apiProject = Join-Path $repoRoot 'MistakenLab.API\MistakenLab.API.csproj'
$bootstrapProject = Join-Path $repoRoot 'MistakenLab.Bootstrap\MistakenLab.Bootstrap.csproj'
$exampleProject = Join-Path $repoRoot 'MistakenLab.ExamplePlugin\MistakenLab.ExamplePlugin.csproj'
$templateProject = Join-Path $repoRoot 'MistakenLab.Template\MistakenLab.Template.csproj'
$templateNuspec = Join-Path $repoRoot 'MistakenLab.Template\MistakenLab.Template.nuspec'

if (-not (Get-Command dotnet -ErrorAction SilentlyContinue))
{
    Write-Host 'dotnet was not found on PATH.' -ForegroundColor Red
    exit 1
}

if (-not (Test-Path -LiteralPath $propsPath))
{
    Write-Host "Could not find $propsPath." -ForegroundColor Red
    exit 1
}

function Get-SupportedVersions
{
    param([string]$Path)

    $content = Get-Content -LiteralPath $Path -Raw
    $versionMatches = [regex]::Matches($content, "MajorVersion\)\s*==\s*'(\d+)'")

    $found = foreach ($match in $versionMatches)
    {
        [int]$match.Groups[1].Value
    }

    return @($found | Sort-Object -Unique)
}

function Clear-ProjectCache
{
    foreach ($projectName in @('MistakenLab.Patcher', 'MistakenLab.API', 'MistakenLab.Bootstrap', 'MistakenLab.ExamplePlugin', 'MistakenLab.Template'))
    {
        $objDirectory = Join-Path (Join-Path $repoRoot $projectName) 'obj'

        if (Test-Path -LiteralPath $objDirectory)
        {
            Get-ChildItem -LiteralPath $objDirectory -Filter 'v*' -Directory -ErrorAction SilentlyContinue | ForEach-Object {
                Remove-Item -LiteralPath $_.FullName -Recurse -Force -ErrorAction SilentlyContinue
            }
            Get-ChildItem -LiteralPath $objDirectory -Filter 'project.assets.json' -File -ErrorAction SilentlyContinue | ForEach-Object {
                Remove-Item -LiteralPath $_.FullName -Force -ErrorAction SilentlyContinue
            }
        }
    }
}

function Invoke-VersionBuild
{
    param(
        [string]$Label,
        [string]$ProjectPath,
        [int]$Version
    )

    Write-Host "  $Label" -ForegroundColor Cyan

    $arguments = @(
        'build',
        $ProjectPath,
        '--configuration', $Configuration,
        "--property:MajorVersion=$Version",
        "--property:SolutionDir=$solutionDirectory",
        '--disable-build-servers',
        '--nologo',
        '--verbosity', 'minimal'
    )

    $output = & dotnet @arguments 2>&1
    $exitCode = $LASTEXITCODE

    foreach ($line in $output)
    {
        Write-Host "    $line"
    }

    if ($exitCode -eq 0)
    {
        Write-Host "    PASS" -ForegroundColor Green
    }
    else
    {
        Write-Host "    FAIL (exit $exitCode)" -ForegroundColor Red
    }

    return $exitCode
}

function Invoke-VersionPack
{
    param(
        [string]$Label,
        [string]$ProjectPath,
        [int]$Version,
        [string]$OutputPath
    )

    Write-Host "  Pack $Label (v$Version)" -ForegroundColor Cyan

    $arguments = @(
        'pack',
        $ProjectPath,
        '--configuration', $Configuration,
        "--property:MajorVersion=$Version",
        "--property:SolutionDir=$solutionDirectory",
        '--output', $OutputPath,
        '--disable-build-servers',
        '--nologo',
        '--verbosity', 'minimal'
    )

    $output = & dotnet @arguments 2>&1
    $exitCode = $LASTEXITCODE

    foreach ($line in $output)
    {
        Write-Host "    $line"
    }

    if ($exitCode -eq 0)
    {
        Write-Host "    PASS" -ForegroundColor Green
    }
    else
    {
        Write-Host "    FAIL (exit $exitCode)" -ForegroundColor Red
    }

    return $exitCode
}

function Invoke-TemplatePack
{
    param(
        [string]$NuspecPath,
        [string]$OutputPath
    )

    Write-Host "  MistakenLab.Template" -ForegroundColor Cyan

    $templateDir = Split-Path -Parent $NuspecPath
    $tempProj = Join-Path ([System.IO.Path]::GetTempPath()) "MistakenLab.Template.Pack.$([System.Guid]::NewGuid().ToString('N')).csproj"

    $projContent = @"
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>netstandard2.0</TargetFramework>
    <NuspecFile>$NuspecPath</NuspecFile>
    <NuspecBasePath>$templateDir</NuspecBasePath>
    <IncludeBuildOutput>false</IncludeBuildOutput>
    <NoBuild>true</NoBuild>
    <NoWarn>`$(NoWarn);NU5128</NoWarn>
  </PropertyGroup>
</Project>
"@
    Set-Content -LiteralPath $tempProj -Value $projContent -Encoding UTF8

    try
    {
        $arguments = @(
            'pack',
            $tempProj,
            '--output', $OutputPath,
            '--nologo',
            '--verbosity', 'minimal'
        )

        $output = & dotnet @arguments 2>&1
        $exitCode = $LASTEXITCODE

        foreach ($line in $output)
        {
            Write-Host "    $line"
        }

        if ($exitCode -eq 0)
        {
            Write-Host "    PASS" -ForegroundColor Green
        }
        else
        {
            Write-Host "    FAIL (exit $exitCode)" -ForegroundColor Red
        }

        return $exitCode
    }
    finally
    {
        if (Test-Path -LiteralPath $tempProj)
        {
            Remove-Item -LiteralPath $tempProj -Force -ErrorAction SilentlyContinue
        }
    }
}

if (-not $Versions -or $Versions.Count -eq 0)
{
    $Versions = Get-SupportedVersions -Path $propsPath
}

if (-not $Versions -or $Versions.Count -eq 0)
{
    Write-Host 'No supported versions were found in MistakenLab.props.' -ForegroundColor Red
    exit 1
}

$Versions = @($Versions | Sort-Object -Unique)
$results = New-Object System.Collections.Generic.List[object]

Write-Host ''
Write-Host 'MistakenLab multi-version build' -ForegroundColor Yellow
Write-Host "  Configuration: $Configuration"
Write-Host "  Versions:      $($Versions -join ', ')"
if ($Pack)
{
    if (-not (Test-Path -LiteralPath $PackageOutput))
    {
        New-Item -ItemType Directory -Path $PackageOutput -Force | Out-Null
    }
    Write-Host "  Package Output: $PackageOutput"

    # Ensure local package source is registered so newly packed packages can be consumed immediately
    $existingSources = & dotnet nuget list source 2>&1
    if ($existingSources -notmatch [regex]::Escape($PackageOutput))
    {
        Write-Host "  Registering local NuGet source 'MistakenLab-Local' -> $PackageOutput" -ForegroundColor Cyan
        & dotnet nuget add source $PackageOutput --name 'MistakenLab-Local' | Out-Null
    }
}
Write-Host ''

foreach ($version in $Versions)
{
    Write-Host "=== v$version ===" -ForegroundColor Yellow
    Clear-ProjectCache

    $referenceDirectory = Join-Path (Join-Path $repoRoot 'deps') "v$version"
    $referenceAssembly = Join-Path $referenceDirectory 'Assembly-CSharp.dll'

    if (-not (Test-Path -LiteralPath $referenceAssembly))
    {
        Write-Host "  Missing reference assembly: $referenceAssembly" -ForegroundColor Red
        $results.Add([pscustomobject]@{
            Version   = $version
            Patcher   = 'SKIP'
            API       = 'SKIP'
            Bootstrap = 'SKIP'
            Example   = 'SKIP'
            Pack      = 'SKIP'
            Missing   = $true
        })
        Write-Host ''
        continue
    }

    $patcherExitCode = Invoke-VersionBuild -Label 'MistakenLab.Patcher' -ProjectPath $patcherProject -Version $version

    if ($patcherExitCode -ne 0)
    {
        $results.Add([pscustomobject]@{
            Version   = $version
            Patcher   = 'FAIL'
            API       = 'SKIP'
            Bootstrap = 'SKIP'
            Example   = 'SKIP'
            Pack      = 'SKIP'
        })
        Write-Host ''
        continue
    }

    $apiExitCode = Invoke-VersionBuild -Label 'MistakenLab.API' -ProjectPath $apiProject -Version $version

    if ($apiExitCode -ne 0)
    {
        $results.Add([pscustomobject]@{
            Version   = $version
            Patcher   = 'PASS'
            API       = 'FAIL'
            Bootstrap = 'SKIP'
            Example   = 'SKIP'
            Pack      = 'SKIP'
        })
        Write-Host ''
        continue
    }

    $packStatus = 'SKIP'
    if ($Pack)
    {
        $packExitCode = Invoke-VersionPack -Label 'MistakenLab.API' -ProjectPath $apiProject -Version $version -OutputPath $PackageOutput
        $packStatus = if ($packExitCode -eq 0) { 'PASS' } else { 'FAIL' }
    }

    $exampleStatus = 'SKIP'

    if (-not $SkipExample)
    {
        $exampleExitCode = Invoke-VersionBuild -Label 'MistakenLab.ExamplePlugin' -ProjectPath $exampleProject -Version $version
        $exampleStatus = if ($exampleExitCode -eq 0) { 'PASS' } else { 'FAIL' }
    }

    $bootstrapExitCode = Invoke-VersionBuild -Label 'MistakenLab.Bootstrap' -ProjectPath $bootstrapProject -Version $version
    $bootstrapStatus = if ($bootstrapExitCode -eq 0) { 'PASS' } else { 'FAIL' }

    $results.Add([pscustomobject]@{
        Version   = $version
        Patcher   = 'PASS'
        API       = 'PASS'
        Bootstrap = $bootstrapStatus
        Example   = $exampleStatus
        Pack      = $packStatus
    })

    Write-Host ''
}

if ($Pack)
{
    Write-Host '=== MistakenLab.Template ===' -ForegroundColor Yellow
    $templatePackExitCode = Invoke-TemplatePack -NuspecPath $templateNuspec -OutputPath $PackageOutput
    if ($templatePackExitCode -ne 0)
    {
        Write-Host 'Packaging MistakenLab.Template failed.' -ForegroundColor Red
        exit 1
    }
    Write-Host ''
}

Write-Host '=== Summary ===' -ForegroundColor Yellow
$summary = if ($Pack) {
    $results | Select-Object Version, Patcher, API, Bootstrap, Example, Pack
} else {
    $results | Select-Object Version, Patcher, API, Bootstrap, Example
}
Write-Host (($summary | Format-Table -AutoSize | Out-String).TrimEnd())
Write-Host ''

$failed = @($results | Where-Object {
    $_.Missing -or
    $_.Patcher -ne 'PASS' -or
    $_.API -ne 'PASS' -or
    $_.Bootstrap -ne 'PASS' -or
    ($_.Example -ne 'PASS' -and $_.Example -ne 'SKIP') -or
    ($Pack -and $_.Pack -ne 'PASS')
})

if ($failed.Count -gt 0)
{
    $failedVersions = ($failed | ForEach-Object { "v$($_.Version)" }) -join ', '
    Write-Host "Build failed for: $failedVersions" -ForegroundColor Red
    exit 1
}

Write-Host 'All supported versions built successfully.' -ForegroundColor Green
exit 0
