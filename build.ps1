<#
.SYNOPSIS
    Compiles ScreenDock.cs, installs com.mdj.screendock.sdPlugin into Elgato Stream Deck,
    and optionally packages dist\ScreenDock.streamDeckPlugin for GitHub Releases.
.PARAMETER NoRestart
    Skip restarting the Elgato Stream Deck application after installing.
.PARAMETER Package
    Build a clean, distributable dist\ScreenDock.streamDeckPlugin archive.
#>
param(
    [switch]$NoRestart,
    [switch]$Package,
    [switch]$SkipUiBuild
)

$ErrorActionPreference = 'Stop'
$srcDir = Split-Path -Parent $MyInvocation.MyCommand.Path
$pluginId = 'com.mdj.screendock.sdPlugin'
$pluginDir = Join-Path $env:APPDATA "Elgato\StreamDeck\Plugins\$pluginId"
$imgsDir = Join-Path $pluginDir 'imgs'
$uiOutDir = Join-Path $pluginDir 'ui'

# 1. Locate .NET Framework C# compiler
$csc = Get-ChildItem 'C:\Windows\Microsoft.NET\Framework64\v4.*\csc.exe' -ErrorAction SilentlyContinue | Select-Object -First 1 -ExpandProperty FullName
if (-not $csc) { throw "Could not find .NET Framework 4.x csc.exe" }

# 1b. Build React + Tailwind v4 dashboard if present
$dashDir = Join-Path $srcDir 'dashboard'
if (-not $SkipUiBuild -and (Test-Path (Join-Path $dashDir 'package.json'))) {
    Write-Host "Building React + Tailwind v4 dashboard..." -ForegroundColor Cyan
    Push-Location $dashDir
    try {
        if (-not (Test-Path (Join-Path $dashDir 'node_modules'))) {
            & npm install
            if ($LASTEXITCODE -ne 0) { throw "Dashboard npm install failed" }
        }
        & npm run build
        if ($LASTEXITCODE -ne 0) { throw "Dashboard build failed" }
    } finally {
        Pop-Location
    }
}

# 2. Compile ScreenDock.exe
$exeOut = Join-Path $srcDir 'ScreenDock.exe'
Write-Host "Compiling ScreenDock.exe..." -ForegroundColor Cyan
& $csc /nologo /target:winexe /platform:x64 /optimize+ `
    /r:System.dll /r:System.Core.dll /r:System.Drawing.dll /r:System.Web.Extensions.dll `
    "/out:$exeOut" (Join-Path $srcDir 'src\*.cs')
if ($LASTEXITCODE -ne 0) { throw "Compilation failed (exit code $LASTEXITCODE)" }

# 3. Stop Stream Deck before replacing binary
if (-not $NoRestart) {
    Stop-Process -Name 'StreamDeck' -Force -ErrorAction SilentlyContinue
    Stop-Process -Name 'ScreenDock' -Force -ErrorAction SilentlyContinue
    Start-Sleep -Seconds 2
}

# 4. Copy plugin files
New-Item -ItemType Directory -Force -Path $imgsDir | Out-Null
New-Item -ItemType Directory -Force -Path $uiOutDir | Out-Null
Copy-Item -Force $exeOut (Join-Path $pluginDir 'ScreenDock.exe')
Copy-Item -Force (Join-Path $srcDir 'manifest.json') (Join-Path $pluginDir 'manifest.json')
if (-not (Test-Path (Join-Path $pluginDir 'config.json'))) {
    Copy-Item -Force (Join-Path $srcDir 'config.json') (Join-Path $pluginDir 'config.json')
}
if (Test-Path (Join-Path $srcDir 'ui')) {
    Copy-Item -Recurse -Force (Join-Path $srcDir 'ui\*') $uiOutDir
}

# 5. Generate manifest icons if missing
Add-Type -AssemblyName System.Drawing
function Ensure-BadgeIcon($path, $size, $bgHex, $accentHex, $label) {
    if (Test-Path $path) { return }
    $bmp = New-Object System.Drawing.Bitmap($size, $size)
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
    $g.TextRenderingHint = [System.Drawing.Text.TextRenderingHint]::AntiAliasGridFit
    $bg = [System.Drawing.ColorTranslator]::FromHtml($bgHex)
    $acc = [System.Drawing.ColorTranslator]::FromHtml($accentHex)
    $g.Clear($bg)
    $penW = [Math]::Max(2, [int]($size / 24))
    $pen = New-Object System.Drawing.Pen($acc, $penW)
    $pad = [int]($size * 0.12)
    $g.DrawRectangle($pen, $pad, $pad, $size - 2*$pad, $size - 2*$pad)
    if ($label) {
        $fSize = [Math]::Max(9, [int]($size * 0.34))
        $font = New-Object System.Drawing.Font('Segoe UI', $fSize, [System.Drawing.FontStyle]::Bold)
        $brush = New-Object System.Drawing.SolidBrush($acc)
        $sf = New-Object System.Drawing.StringFormat
        $sf.Alignment = [System.Drawing.StringAlignment]::Center
        $sf.LineAlignment = [System.Drawing.StringAlignment]::Center
        $g.DrawString($label, $font, $brush, (New-Object System.Drawing.RectangleF(0, 0, $size, $size)), $sf)
    }
    $g.Dispose()
    $bmp.Save($path, [System.Drawing.Imaging.ImageFormat]::Png)
    $bmp.Dispose()
}

Ensure-BadgeIcon (Join-Path $imgsDir 'plugin.png') 72 '#12151B' '#38BDF8' 'SD'
Ensure-BadgeIcon (Join-Path $imgsDir 'plugin@2x.png') 144 '#12151B' '#38BDF8' 'SD'
Ensure-BadgeIcon (Join-Path $imgsDir 'category.png') 28 '#12151B' '#38BDF8' 'D'
Ensure-BadgeIcon (Join-Path $imgsDir 'category@2x.png') 56 '#12151B' '#38BDF8' 'D'
Ensure-BadgeIcon (Join-Path $imgsDir 'left.png') 20 '#12151B' '#22D3EE' '2'
Ensure-BadgeIcon (Join-Path $imgsDir 'left@2x.png') 40 '#12151B' '#22D3EE' '2'
Ensure-BadgeIcon (Join-Path $imgsDir 'mid.png') 20 '#12151B' '#60A5FA' '1'
Ensure-BadgeIcon (Join-Path $imgsDir 'mid@2x.png') 40 '#12151B' '#60A5FA' '1'
Ensure-BadgeIcon (Join-Path $imgsDir 'slot-empty.png') 72 '#101217' '#2A3140' ''
Ensure-BadgeIcon (Join-Path $imgsDir 'slot-empty@2x.png') 144 '#101217' '#2A3140' ''

Write-Host "Installed to $pluginDir" -ForegroundColor Green

# 6. Optional distributable .streamDeckPlugin package
if ($Package) {
    $distDir = Join-Path $srcDir 'dist'
    $stageRoot = Join-Path $distDir 'stage'
    $stagePlugin = Join-Path $stageRoot $pluginId
    if (Test-Path $stageRoot) { Remove-Item -Recurse -Force $stageRoot }
    New-Item -ItemType Directory -Force -Path (Join-Path $stagePlugin 'imgs') | Out-Null
    New-Item -ItemType Directory -Force -Path (Join-Path $stagePlugin 'ui') | Out-Null

    Copy-Item -Force $exeOut (Join-Path $stagePlugin 'ScreenDock.exe')
    Copy-Item -Force (Join-Path $srcDir 'manifest.json') (Join-Path $stagePlugin 'manifest.json')
    Copy-Item -Force (Join-Path $srcDir 'config.json') (Join-Path $stagePlugin 'config.json')
    Copy-Item -Force (Join-Path $imgsDir '*') (Join-Path $stagePlugin 'imgs')
    Copy-Item -Recurse -Force (Join-Path $srcDir 'ui\*') (Join-Path $stagePlugin 'ui')

    $pkgPath = Join-Path $distDir 'WindowMentor.streamDeckPlugin'
    $zipTemp = Join-Path $distDir 'WindowMentor.zip'
    if (Test-Path $pkgPath) { Remove-Item -Force $pkgPath }
    if (Test-Path $zipTemp) { Remove-Item -Force $zipTemp }

    Compress-Archive -Path $stagePlugin -DestinationPath $zipTemp -CompressionLevel Optimal
    Move-Item -Force $zipTemp $pkgPath
    Remove-Item -Recurse -Force $stageRoot
    Write-Host "Packaged release binary: $pkgPath" -ForegroundColor Green
}

# 7. Relaunch Stream Deck detached
if (-not $NoRestart) {
    $sdExe = 'C:\Program Files\Elgato\StreamDeck\StreamDeck.exe'
    if (Test-Path $sdExe) {
        $null = Invoke-CimMethod -ClassName Win32_Process -MethodName Create -Arguments @{ CommandLine = "`"$sdExe`"" }
        Write-Host "Stream Deck relaunched." -ForegroundColor Green
    }
}
