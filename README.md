<p align="center">
  <img src="src/BatteryPulse/Assets/BatteryPulse.png" width="120" alt="BatteryPulse logo">
</p>

# BatteryPulse

Lightweight Windows battery dashboard (C# WPF, .NET 8) – live charge, battery health, charge/discharge watts, time-to-full, capacity and cycle count, with a pinnable see-through overlay like a Game Bar widget. Portable single EXE, CSV logging, tray icon.

## Features

- **Live readings** – charge %, charging state, charge / discharge rate (W), voltage, time to full or time left
- **Battery health** – full-charge capacity vs design capacity, shown as a gauge
- **Capacity** – design, full-charge and remaining capacity (mWh / Wh)
- **Device info** – model, manufacturer, serial number, chemistry, cycle count (when the firmware exposes them)
- **Pinnable overlay** – stays on top, see-through background, compact view, click-through (like a pinned Xbox Game Bar widget)
- **Resizable** – drag the corner grip or use Ctrl + mouse wheel; normal window and overlay keep separate sizes
- **Tray icon** – live battery level, display mode (percent / watts / mWh), size presets, pin toggle
- **Alerts** – low-battery threshold and sudden-drop-while-charging notifications
- **CSV log** – every reading is appended to `BatteryPulse.csv` beside the EXE
- Dark / light theme, session history graph, portable (no registry, no admin rights)

## Shortcuts

| Action | How |
|---|---|
| Pin / unpin overlay | `Ctrl + Shift + B` (global), the pin button, or tray menu → **Pin overlay** |
| Resize | Drag the bottom-right grip, `Ctrl` + mouse wheel, tray menu → **Window / Overlay size**, or Settings |
| Move | Drag the title bar (before pinning when click-through is on) |
| Close to tray | ✕ button – the app keeps monitoring; tray menu → **Exit** to quit |

## Install

Download `BatteryPulse.exe` from the [Releases](../../releases) page and run it from any writable folder (settings and the CSV log are saved beside it).

Or build and install from source (per-user, no admin rights, needs the [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)):

```powershell
.\scripts\Install.ps1              # build, copy to %LOCALAPPDATA%\Programs\BatteryPulse, Start Menu + Desktop shortcuts
.\scripts\Install.ps1 -AutoStart   # also start with Windows
.\scripts\Install.ps1 -Uninstall   # remove the app and its shortcuts
```

## Build

```powershell
dotnet run --project .\src\BatteryPulse\BatteryPulse.csproj   # run from source
.\scripts\Publish-Portable.ps1                                  # self-contained single EXE in .\dist
python .\scripts\make_icon.py                                   # regenerate the logo (needs Pillow)
```

## Notes

- Sensor values come from the Windows power API and WMI (`Win32_Battery`, `root\WMI` battery classes). Some laptops do not expose every value; missing ones show as `N/A` or `--`.
- Time to full / time left are estimates based on the current charge or discharge rate.
- The history graph covers the current session only; the CSV log is permanent.
- The language picker is in place, but most interface text is still English.

## License

[MIT](LICENSE)
