[CmdletBinding()]
param(
    [ValidateSet("Debug", "Release")]
    [string]$Configuration = "Release",

    [ValidateSet("win-x64")]
    [string]$Runtime = "win-x64",

    [ValidatePattern("^\d+\.\d+\.\d+([-.][0-9A-Za-z.-]+)?$")]
    [string]$Version = "1.0.1",

    [ValidateSet("All", "FrameworkDependent", "SelfContained")]
    [string]$Variant = "All",

    [switch]$KeepLocalState
)

$ErrorActionPreference = "Stop"

$repoRoot = Split-Path -Parent $PSScriptRoot
$projectPath = Join-Path $repoRoot "src\ColorPicker.App\ColorPicker.App.csproj"
$publishRoot = Join-Path $repoRoot "artifacts\publish"
$packageRoot = Join-Path $repoRoot "artifacts\packages"

New-Item -ItemType Directory -Path $publishRoot -Force | Out-Null
New-Item -ItemType Directory -Path $packageRoot -Force | Out-Null

function Reset-LocalUserState {
    $settingsDir = Join-Path $env:LOCALAPPDATA "ColorPicker"
    if (Test-Path -LiteralPath $settingsDir) {
        $backupRoot = Join-Path $repoRoot "artifacts\local-state-backup"
        $backupDir = Join-Path $backupRoot (Get-Date -Format "yyyyMMdd-HHmmss")
        New-Item -ItemType Directory -Path $backupDir -Force | Out-Null
        Copy-Item -LiteralPath $settingsDir -Destination (Join-Path $backupDir "ColorPicker") -Recurse -Force
        Remove-Item -LiteralPath $settingsDir -Recurse -Force
        Write-Host "    Removed $settingsDir (backup: $backupDir)"
    }

    $shortcutKey = "HKCU:\Software\ColorPicker"
    if (Test-Path -LiteralPath $shortcutKey) {
        Remove-Item -LiteralPath $shortcutKey -Recurse -Force
        Write-Host "    Removed registry key $shortcutKey"
    }

    $runKey = "HKCU:\Software\Microsoft\Windows\CurrentVersion\Run"
    if ($null -ne (Get-ItemProperty -LiteralPath $runKey -Name "ColorPicker" -ErrorAction SilentlyContinue)) {
        Remove-ItemProperty -LiteralPath $runKey -Name "ColorPicker"
        Write-Host "    Removed startup value $runKey\ColorPicker"
    }
}

if (-not $KeepLocalState) {
    Write-Host "==> Resetting local user state so the package starts clean"
    Reset-LocalUserState
}

function Invoke-ColorPickerPublish {
    param(
        [Parameter(Mandatory)]
        [string]$Kind
    )

    $isSelfContained = $Kind -eq "self-contained"
    $suffix = if ($isSelfContained) { "$Runtime-self-contained" } else { $Runtime }
    $publishDir = Join-Path $publishRoot "ColorPicker-$suffix"
    $packagePath = Join-Path $packageRoot "ColorPicker-$Version-$suffix.zip"

    if (Test-Path -LiteralPath $publishDir) {
        Remove-Item -LiteralPath $publishDir -Recurse -Force
    }

    New-Item -ItemType Directory -Path $publishDir -Force | Out-Null

    $publishArgs = @(
        "publish",
        $projectPath,
        "--configuration", $Configuration,
        "--runtime", $Runtime,
        "--self-contained", $isSelfContained.ToString().ToLowerInvariant(),
        "--output", $publishDir,
        "-p:Version=$Version",
        "-p:PublishSingleFile=true",
        "-p:DebugType=None",
        "-p:DebugSymbols=false"
    )
    if ($isSelfContained) {
        $publishArgs += "-p:IncludeNativeLibrariesForSelfExtract=true"
        $publishArgs += "-p:EnableCompressionInSingleFile=true"
    }

    Write-Host "==> Publishing $Kind ($Runtime)"
    dotnet @publishArgs

    if ($LASTEXITCODE -ne 0) {
        throw "dotnet publish failed for $Kind with exit code $LASTEXITCODE."
    }

    $executablePath = Join-Path $publishDir "ColorPicker.exe"
    if (-not (Test-Path -LiteralPath $executablePath)) {
        throw "Published executable was not found: $executablePath"
    }

    $extraFiles = @(Get-ChildItem -LiteralPath $publishDir -Force | Where-Object { $_.Name -ne "ColorPicker.exe" })
    if ($extraFiles.Count -gt 0) {
        $extraNames = ($extraFiles | ForEach-Object { $_.Name }) -join ", "
        throw "Single-file publish produced unexpected extra files: $extraNames"
    }

    if (Test-Path -LiteralPath $packagePath) {
        Remove-Item -LiteralPath $packagePath -Force
    }

    Compress-Archive -Path (Join-Path $publishDir "*") -DestinationPath $packagePath

    $sizeMb = [math]::Round((Get-Item -LiteralPath $packagePath).Length / 1MB, 2)
    Write-Host "    Published: $publishDir"
    Write-Host "    Package:   $packagePath ($sizeMb MB)"
}

switch ($Variant) {
    "FrameworkDependent" { Invoke-ColorPickerPublish -Kind "framework-dependent" }
    "SelfContained" { Invoke-ColorPickerPublish -Kind "self-contained" }
    default {
        Invoke-ColorPickerPublish -Kind "framework-dependent"
        Invoke-ColorPickerPublish -Kind "self-contained"
    }
}

$packages = Get-ChildItem -LiteralPath $packageRoot -Filter "ColorPicker-$Version-*.zip"
Write-Host "Done. $($packages.Count) package(s) for version $Version in $packageRoot"
