# BatteryPulse - Windows battery dashboard
# Copyright (c) 2026 kamalesh - https://github.com/kamalesh1145/BatteryPulse
# Licensed under the MIT License. See the LICENSE file in the project root.
# SPDX-License-Identifier: MIT

# Installs BatteryPulse for the current user (no admin needed).
#   .\scripts\Install.ps1              build + install + shortcuts
#   .\scripts\Install.ps1 -Uninstall   remove app and shortcuts
#   .\scripts\Install.ps1 -AutoStart   also start with Windows (minimized setting applies)
param([switch]$Uninstall, [switch]$AutoStart, [switch]$NoBuild)
$ErrorActionPreference = 'Stop'
$root    = Split-Path $PSScriptRoot -Parent
$target  = Join-Path $env:LOCALAPPDATA 'Programs\BatteryPulse'
$exe     = Join-Path $target 'BatteryPulse.exe'
$links   = @(
  (Join-Path ([Environment]::GetFolderPath('Programs')) 'BatteryPulse.lnk'),
  (Join-Path ([Environment]::GetFolderPath('Desktop'))  'BatteryPulse.lnk')
)
$startup = Join-Path ([Environment]::GetFolderPath('Startup')) 'BatteryPulse.lnk'

Get-Process BatteryPulse -ErrorAction SilentlyContinue | Stop-Process -Force
Start-Sleep -Milliseconds 500

if ($Uninstall) {
  ($links + $startup) | Where-Object { Test-Path $_ } | Remove-Item -Force
  if (Test-Path $target) { Remove-Item $target -Recurse -Force }
  Write-Host 'BatteryPulse uninstalled.' -ForegroundColor Yellow
  return
}

if (-not $NoBuild) {
  Push-Location $root
  try { & (Join-Path $PSScriptRoot 'Publish-Portable.ps1') } finally { Pop-Location }
}
New-Item -ItemType Directory -Force $target | Out-Null
# close the app again in case it was started while building
Get-Process BatteryPulse -ErrorAction SilentlyContinue | Stop-Process -Force
Start-Sleep -Milliseconds 800
Copy-Item (Join-Path $root 'dist\BatteryPulse.exe') $exe -Force   # settings/CSV beside the EXE are kept

$shell = New-Object -ComObject WScript.Shell
$all = $links; if ($AutoStart) { $all += $startup }
foreach ($l in $all) {
  $s = $shell.CreateShortcut($l)
  $s.TargetPath = $exe; $s.WorkingDirectory = $target
  $s.IconLocation = "$exe,0"; $s.Description = 'BatteryPulse - battery dashboard'
  $s.Save()
}
# refresh the icon cache so the new logo shows immediately
& ie4uinit.exe -show 2>$null
Write-Host "Installed to $exe" -ForegroundColor Green
