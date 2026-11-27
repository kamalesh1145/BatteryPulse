# BatteryPulse - Windows battery dashboard
# Copyright (c) 2026 kamalesh - https://github.com/kamalesh1145/BatteryPulse
# Licensed under the MIT License. See the LICENSE file in the project root.
# SPDX-License-Identifier: MIT

$ErrorActionPreference='Stop'
dotnet publish .\src\BatteryPulse\BatteryPulse.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -o .\dist
Write-Host 'Portable build in .\dist\BatteryPulse.exe' -ForegroundColor Green
