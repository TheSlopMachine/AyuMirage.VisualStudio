#Requires -Version 7
<#
.SYNOPSIS
    Installs Zed's default fonts (Lilex and IBM Plex Sans) for the current user and, optionally,
    imports settings/AyuMirage.Fonts.vssettings into Visual Studio.

.DESCRIPTION
    Downloads pinned releases from the fonts' official GitHub repositories (both under the SIL
    Open Font License), copies the static TTF files to %LOCALAPPDATA%\Microsoft\Windows\Fonts and
    registers them for the current user. No administrator rights are needed.

    The Visual Studio part only changes font faces and sizes (Tools > Options > Environment >
    Fonts and Colors). It is opt-in: pass -ImportSettings, or import the .vssettings file yourself
    via Tools > Import and Export Settings.

.PARAMETER ImportSettings
    After installing the fonts, start Visual Studio and import AyuMirage.Fonts.vssettings.
    Visual Studio must be closed.

.PARAMETER RootSuffix
    With -ImportSettings: Visual Studio root suffix, for example Exp for the experimental instance.

.PARAMETER SkipFontInstall
    Do not download or install fonts (only import the settings).

.EXAMPLE
    ./scripts/Set-AyuMirageFonts.ps1
    Installs the fonts only.

.EXAMPLE
    ./scripts/Set-AyuMirageFonts.ps1 -ImportSettings
    Installs the fonts and switches Visual Studio's editor and UI fonts to them.
#>
[CmdletBinding(SupportsShouldProcess)]
param(
    [switch] $ImportSettings,
    [string] $RootSuffix,
    [switch] $SkipFontInstall
)

$ErrorActionPreference = 'Stop'
$repoRoot = Split-Path $PSScriptRoot -Parent

# Pinned upstream releases. Update the version and the file pattern together.
$fonts = @(
    @{
        Name    = 'Lilex'
        Url     = 'https://github.com/mishamyrt/Lilex/releases/download/2.630/Lilex.zip'
        # Static styles only (Lilex-Regular.ttf, Lilex-BoldItalic.ttf, ...), no variable fonts.
        Pattern = '^Lilex-[A-Za-z]+\.ttf$'
    },
    @{
        Name    = 'IBM Plex Sans'
        Url     = 'https://github.com/IBM/plex/releases/download/%40ibm/plex-sans%401.3.6/ibm-plex-sans.zip'
        # IBMPlexSans-Regular.ttf, IBMPlexSans-SemiBoldItalic.ttf, ... (not Condensed or variable).
        Pattern = '^IBMPlexSans-[A-Za-z]+\.ttf$'
    }
)

Add-Type -Namespace AyuMirage -Name FontApi -MemberDefinition @'
[System.Runtime.InteropServices.DllImport("gdi32.dll", CharSet = System.Runtime.InteropServices.CharSet.Unicode)]
public static extern int AddFontResourceW(string file);
[System.Runtime.InteropServices.DllImport("user32.dll", CharSet = System.Runtime.InteropServices.CharSet.Unicode)]
public static extern System.IntPtr SendMessageTimeoutW(System.IntPtr hWnd, uint msg, System.IntPtr wParam, System.IntPtr lParam, uint flags, uint timeout, out System.IntPtr result);
'@

function Get-FontFaceName([string] $path) {
    # The font's full name ("Lilex Bold Italic", "IBM Plex Sans SemiBold"), which Windows uses for
    # the registry entry. Read straight from the TrueType 'name' table: Windows/Unicode/US English.
    $bytes = [IO.File]::ReadAllBytes($path)
    $u16 = { param($o) ([int]$bytes[$o] -shl 8) -bor $bytes[$o + 1] }
    $u32 = { param($o) ([long](& $u16 $o) -shl 16) -bor (& $u16 ($o + 2)) }

    $table = $null
    for ($i = 0; $i -lt (& $u16 4); $i++) {
        $record = 12 + 16 * $i
        if ([Text.Encoding]::ASCII.GetString($bytes, $record, 4) -eq 'name') { $table = [int](& $u32 ($record + 8)); break }
    }
    if ($null -eq $table) { throw "No name table in $path." }

    $strings = $table + (& $u16 ($table + 4))
    $names = @{}
    for ($i = 0; $i -lt (& $u16 ($table + 2)); $i++) {
        $record = $table + 6 + 12 * $i
        $platform, $encoding, $language, $id, $length, $offset = 0..5 | ForEach-Object { & $u16 ($record + 2 * $_) }
        if ($platform -eq 3 -and $encoding -eq 1 -and $language -eq 0x409) {
            $names[$id] = [Text.Encoding]::BigEndianUnicode.GetString($bytes, $strings + $offset, $length)
        }
    }
    if ($names[4]) { return $names[4] }
    if ($names[1]) { return (@($names[1], $names[2]) -ne 'Regular' -ne $null) -join ' ' }
    throw "No English font name in $path."
}

function Install-FontFiles([hashtable] $font, [string] $workDir) {
    $zip = Join-Path $workDir "$($font.Name).zip"
    Write-Host "==> Downloading $($font.Name)" -ForegroundColor Cyan
    Invoke-WebRequest -Uri $font.Url -OutFile $zip -UseBasicParsing

    $extracted = Join-Path $workDir $font.Name
    Expand-Archive -Path $zip -DestinationPath $extracted -Force

    # Pick one file per style; skip variable-font and web folders.
    $files = Get-ChildItem $extracted -Recurse -File -Filter *.ttf |
        Where-Object { $_.Name -match $font.Pattern -and $_.FullName -notmatch '(?i)[\\/](variable|web|woff2?)[\\/]' } |
        Sort-Object { $_.FullName.Length } |
        Group-Object Name | ForEach-Object { $_.Group[0] }
    if (-not $files) { throw "No font files matching '$($font.Pattern)' in $($font.Url)." }

    $target = Join-Path $env:LOCALAPPDATA 'Microsoft\Windows\Fonts'
    New-Item -ItemType Directory -Force $target | Out-Null
    $registry = 'HKCU:\Software\Microsoft\Windows NT\CurrentVersion\Fonts'
    if (-not (Test-Path $registry)) { New-Item $registry -Force | Out-Null }

    foreach ($file in $files) {
        $destination = Join-Path $target $file.Name
        if ($PSCmdlet.ShouldProcess($destination, 'Install font')) {
            # A loaded font file cannot be overwritten, so only copy when it differs (or is missing).
            $same = (Test-Path $destination) -and (Get-FileHash $destination).Hash -eq (Get-FileHash $file.FullName).Hash
            if (-not $same) { Copy-Item $file.FullName $destination -Force }
            Set-ItemProperty $registry -Name "$(Get-FontFaceName $file.FullName) (TrueType)" -Value $destination
            [void][AyuMirage.FontApi]::AddFontResourceW($destination)
        }
    }
    Write-Host "    $($files.Count) files installed to $target"
}

if (-not $SkipFontInstall) {
    $workDir = Join-Path ([IO.Path]::GetTempPath()) ("AyuMirageFonts-" + [Guid]::NewGuid().ToString('N'))
    New-Item -ItemType Directory $workDir | Out-Null
    try {
        foreach ($font in $fonts) { Install-FontFiles $font $workDir }
        # Tell running applications that the font list changed (WM_FONTCHANGE).
        $result = [IntPtr]::Zero
        [void][AyuMirage.FontApi]::SendMessageTimeoutW([IntPtr]0xffff, 0x001D, [IntPtr]::Zero, [IntPtr]::Zero, 2, 1000, [ref]$result)
    }
    finally {
        Remove-Item $workDir -Recurse -Force -ErrorAction SilentlyContinue
    }
}

if ($ImportSettings) {
    $vswhere = Join-Path ${env:ProgramFiles(x86)} 'Microsoft Visual Studio\Installer\vswhere.exe'
    $vs = & $vswhere -latest -prerelease -products * -version '[18.0,19.0)' -property installationPath
    if (-not $vs) { throw 'Visual Studio 2026 was not found.' }
    if (-not $RootSuffix -and (Get-Process devenv -ErrorAction SilentlyContinue)) { throw 'Close Visual Studio before importing the settings.' }

    $settings = Join-Path $repoRoot 'settings\AyuMirage.Fonts.vssettings'
    # The command argument cannot carry a quoted path, so use the 8.3 name if the path has spaces.
    $importPath = $settings
    if ($importPath -match '\s') { $importPath = (New-Object -ComObject Scripting.FileSystemObject).GetFile($settings).ShortPath }
    if ($importPath -match '\s') { throw "Path contains spaces and has no short name: $settings. Import it via Tools > Import and Export Settings." }

    $arguments = "/Command `"Tools.ImportandExportSettings /import:$importPath`""
    if ($RootSuffix) { $arguments = "/rootsuffix $RootSuffix $arguments" }
    if ($PSCmdlet.ShouldProcess('Visual Studio', "Import $settings")) {
        Start-Process (Join-Path $vs 'Common7\IDE\devenv.exe') -ArgumentList $arguments
        Write-Host '==> Visual Studio is starting and importing the font settings.' -ForegroundColor Green
    }
}
elseif (-not $SkipFontInstall) {
    Write-Host '==> Fonts installed. To use them in Visual Studio, run this script with -ImportSettings,' -ForegroundColor Green
    Write-Host '    or import settings\AyuMirage.Fonts.vssettings via Tools > Import and Export Settings.'
}
