# BatteryPulse - Windows battery dashboard
# Copyright (c) 2026 kamalesh - https://github.com/kamalesh1145/BatteryPulse
# Licensed under the MIT License. See the LICENSE file in the project root.
# SPDX-License-Identifier: MIT

$project=Join-Path $PSScriptRoot '..\src\BatteryPulse\BatteryPulse.csproj'
dotnet run --project $project
