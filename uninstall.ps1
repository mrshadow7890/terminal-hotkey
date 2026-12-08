#Requires -Version 5.1
<#
.SYNOPSIS
    Removes TerminalHotkey: autostart entry, running process and installed files.
#>
[CmdletBinding()]
param()

$ErrorActionPreference = "Stop"
$installDir = Join-Path $env:LOCALAPPDATA "TerminalHotkey"
$runKey = "HKCU:\Software\Microsoft\Windows\CurrentVersion\Run"
$runName = "TerminalHotkey"

$value = (Get-ItemProperty -Path $runKey -Name $runName -ErrorAction SilentlyContinue).$runName
if ($null -ne $value) {
    Remove-ItemProperty -Path $runKey -Name $runName
    Write-Host "autostart entry removed" -ForegroundColor Cyan
}

Get-Process TerminalHotkey -ErrorAction SilentlyContinue | Stop-Process -Force
Start-Sleep -Milliseconds 300
Write-Host "process stopped" -ForegroundColor Cyan

if (Test-Path $installDir) {
    Remove-Item $installDir -Recurse -Force
    Write-Host "removed $installDir" -ForegroundColor Cyan
}

Write-Host "done." -ForegroundColor Green
