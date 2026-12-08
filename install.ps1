#Requires -Version 5.1
<#
.SYNOPSIS
    Installs TerminalHotkey: builds it, copies it to %LOCALAPPDATA%\TerminalHotkey,
    registers it for autostart and launches it.

.EXAMPLE
    .\install.ps1
    .\install.ps1 -Hotkey "CTRL+ALT+T" -Target "wt.exe"
#>
[CmdletBinding()]
param(
    [string]$Hotkey = "CTRL+ALT+[",
    [string]$Target = "powershell.exe",
    [switch]$NoAutostart
)

$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $MyInvocation.MyCommand.Path
$installDir = Join-Path $env:LOCALAPPDATA "TerminalHotkey"
$exe = Join-Path $installDir "TerminalHotkey.exe"
$runKey = "HKCU:\Software\Microsoft\Windows\CurrentVersion\Run"
$runName = "TerminalHotkey"

# 1. build (always rebuild: it takes a second and keeps source and binary in sync)
Write-Host "building..." -ForegroundColor Cyan
& (Join-Path $root "build.bat") | Out-Null
$built = Join-Path $root "dist\TerminalHotkey.exe"
if (-not (Test-Path $built)) { throw "build failed: $built not found" }

# 2. stop the previous instance, copy the binary
Get-Process TerminalHotkey -ErrorAction SilentlyContinue | Stop-Process -Force
Start-Sleep -Milliseconds 300
New-Item -ItemType Directory -Force -Path $installDir | Out-Null
Copy-Item $built $exe -Force

# 3. make sure the combination is free before touching autostart
$probe = Start-Process -FilePath $exe -ArgumentList @('--hotkey', "`"$Hotkey`"", '--target', "`"$Target`"", '--test') -Wait -PassThru -WindowStyle Hidden
if ($probe.ExitCode -eq 3) {
    throw "hotkey $Hotkey is already taken by another application; pick another one (-Hotkey)"
}
if ($probe.ExitCode -ne 0) {
    throw "the hotkey could not be registered (exit code $($probe.ExitCode)); check $Hotkey"
}

# 4. autostart entry with the configured arguments
if (-not $NoAutostart) {
    $command = '"{0}" --hotkey "{1}" --target "{2}"' -f $exe, $Hotkey, $Target
    New-ItemProperty -Path $runKey -Name $runName -Value $command -PropertyType String -Force | Out-Null
    Write-Host "autostart: $runName = $command" -ForegroundColor DarkGray
}

# 5. start it now
Start-Process -FilePath $exe -ArgumentList @("--hotkey", $Hotkey, "--target", $Target) -WorkingDirectory $installDir
Start-Sleep -Milliseconds 800

$running = Get-Process TerminalHotkey -ErrorAction SilentlyContinue
if ($running) {
    Write-Host "installed. Press $Hotkey to open $Target." -ForegroundColor Green
    Write-Host "log: $(Join-Path $installDir 'hotkey.log')" -ForegroundColor DarkGray
} else {
    throw "the process did not stay alive; see $(Join-Path $installDir 'hotkey.log')"
}
