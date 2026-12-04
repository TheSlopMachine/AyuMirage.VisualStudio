#Requires -Version 7
<#
.SYNOPSIS
    Builds the Ayu Mirage VSIX (and optionally regenerates the theme first).

.PARAMETER Regenerate
    Re-run tools/ThemeGenerator against the installed Visual Studio's Dark theme before
    packaging. Needed after changing the generator or palette, or after a Visual Studio
    update adds new UI colors.

.PARAMETER Install
    Install the built VSIX into Visual Studio after building (Visual Studio must be closed).

.PARAMETER Experimental
    With -Install: install into the experimental instance (devenv /rootsuffix Exp) instead of
    the regular one, and refresh its configuration so the change shows on the next start.

.PARAMETER Configuration
    MSBuild configuration. Default: Release.

.EXAMPLE
    ./build.ps1 -Regenerate -Install
#>
[CmdletBinding()]
param(
    [switch] $Regenerate,
    [switch] $Install,
    [switch] $Experimental,
    [ValidateSet('Debug', 'Release')]
    [string] $Configuration = 'Release'
)

$ErrorActionPreference = 'Stop'
$root = $PSScriptRoot

$vswhere = Join-Path ${env:ProgramFiles(x86)} 'Microsoft Visual Studio\Installer\vswhere.exe'
if (-not (Test-Path $vswhere)) { throw 'vswhere.exe not found. Install Visual Studio 2026.' }
$vs = & $vswhere -latest -prerelease -products * -version '[18.0,19.0)' -requires Microsoft.VisualStudio.Component.VSSDK -property installationPath
if (-not $vs) {
    throw 'Visual Studio 2026 with the "Visual Studio extension development" workload (VSSDK) was not found.'
}
$msbuild = Join-Path $vs 'MSBuild\Current\Bin\amd64\MSBuild.exe'

if ($Regenerate) {
    Write-Host '==> Regenerating AyuMirage.pkgdef' -ForegroundColor Cyan
    dotnet run --project (Join-Path $root 'tools\ThemeGenerator') -c Release -- --vs $vs --repo $root
    if ($LASTEXITCODE -ne 0) { throw "Theme generation failed ($LASTEXITCODE)." }
}

Write-Host "==> Building VSIX ($Configuration)" -ForegroundColor Cyan
$project = Join-Path $root 'src\AyuMirage.Theme\AyuMirage.Theme.csproj'
& $msbuild $project -restore -nologo -verbosity:minimal "-p:Configuration=$Configuration"
if ($LASTEXITCODE -ne 0) { throw "MSBuild failed ($LASTEXITCODE)." }

$vsix = Join-Path $root "src\AyuMirage.Theme\bin\$Configuration\AyuMirage.Theme.vsix"
if (-not (Test-Path $vsix)) { throw "VSIX not found at $vsix." }

# Sanity-check the package contents.
Add-Type -AssemblyName System.IO.Compression.FileSystem
$zip = [IO.Compression.ZipFile]::OpenRead($vsix)
try {
    $entries = $zip.Entries.FullName
    foreach ($required in 'extension.vsixmanifest', 'manifest.json', 'catalog.json', 'AyuMirage.pkgdef', 'AyuMirage.Theme.pkgdef', 'AyuMirage.Theme.dll', 'AyuMirage.Theme.imagemanifest', 'LICENSE.txt', 'Resources/icon.png') {
        if ($entries -notcontains $required) { throw "VSIX is missing '$required'." }
    }
}
finally {
    $zip.Dispose()
}

$out = Join-Path $root 'artifacts'
New-Item -ItemType Directory -Force $out | Out-Null
Copy-Item $vsix (Join-Path $out 'AyuMirage.vsix') -Force
Write-Host "==> $(Join-Path $out 'AyuMirage.vsix')" -ForegroundColor Green

if ($Install) {
    $installer = Join-Path ${env:ProgramFiles(x86)} 'Microsoft Visual Studio\Installer\resources\app\ServiceHub\Services\Microsoft.VisualStudio.Setup.Service\VsixInstaller\VSIXInstaller.exe'
    if (-not (Test-Path $installer)) { $installer = Join-Path $vs 'Common7\IDE\VSIXInstaller.exe' }
    $instanceId = & $vswhere -path $vs -property instanceId
    $arguments = @('/quiet', "/instanceIds:$instanceId")

    if ($Experimental) {
        # Only the experimental instance has to be closed; its window title ends with "- Exp".
        $arguments += '/rootSuffix:Exp'
    }
    elseif (Get-Process devenv -ErrorAction SilentlyContinue) {
        throw 'Close Visual Studio before installing.'
    }

    $p = Start-Process $installer -ArgumentList ($arguments + "`"$(Join-Path $out 'AyuMirage.vsix')`"") -Wait -PassThru
    if ($p.ExitCode -ne 0) { throw "VSIXInstaller failed ($($p.ExitCode)). See %TEMP%\dd_VSIXInstaller_*.log." }

    if ($Experimental) {
        # A freshly created experimental instance does not always notice new extensions on its
        # own; rebuilding its configuration makes the next start pick them up.
        $p = Start-Process (Join-Path $vs 'Common7\IDE\devenv.com') -ArgumentList '/rootsuffix', 'Exp', '/updateconfiguration' -Wait -PassThru -NoNewWindow
        if ($p.ExitCode -ne 0) { throw "devenv /updateconfiguration failed ($($p.ExitCode))." }
        Write-Host '==> Installed into the experimental instance: devenv /rootsuffix Exp' -ForegroundColor Green
    }
    else {
        Write-Host '==> Installed. Start Visual Studio and pick Tools > Theme > Ayu Mirage.' -ForegroundColor Green
    }
}
