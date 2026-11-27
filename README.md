<p align="center">
  <img src="src/BatteryPulse/Assets/BatteryPulse.png" width="120" alt="BatteryPulse logo">
</p>

# BatteryPulse

Lightweight Windows battery dashboard (C# WPF, .NET 8) – live charge, battery health, charge/discharge watts, time-to-full, capacity and cycle count, with a pinnable see-through overlay like a Game Bar widget. Portable single EXE, CSV logging, tray icon.

**[⬇ Download BatteryPulse.exe](../../releases/latest)** – portable, no install needed (Windows 10/11, 64-bit).

## Why BatteryPulse?

The Windows battery icon only tells you a percentage. When a laptop battery suddenly drains from 100% to 15% in a few minutes, that number does not explain why. BatteryPulse shows **all the details Windows already knows but hides**:

- **Battery health** – how much capacity the battery still has compared to when it was new (e.g. 67% health = it holds only two-thirds of its original charge, so it drains much faster)
- **Real charge and discharge power in watts** – see what is actually draining the battery
- **Design vs full-charge capacity, cycle count, chemistry** – the facts you need to decide whether the battery needs replacing
- **Time to full / time left** based on the live power draw
- **Alerts that protect the battery** – it tells you to unplug at 99% (keeping a battery at 100% on the charger wears it out faster) and to plug in below 30%

## Pin as an overlay – `Ctrl + Shift + B`

Press **`Ctrl + Shift + B`** from anywhere (or the pin button in the title bar, or tray icon → **Pin overlay**) to pin BatteryPulse on top of every window, like a pinned Xbox Game Bar widget:

- stays on top of all apps and games, with a see-through background
- compact view: charge gauge, health gauge, charge / discharge watts
- click-through – it never blocks the mouse; press **`Ctrl + Shift + B`** again to unpin
- docks in the bottom-right corner just above the taskbar
- separate size and transparency for the overlay (tray menu → **Overlay size**, or Settings)

## Notifications

Each alert is shown **once** – it does not repeat until the battery has moved well away from that level again.

| Alert | When |
|---|---|
| **Battery full – unplug the charger** | charging and the battery reaches **99%** |
| **Battery low – plug in** | on battery and at or below **30%** (adjustable in Settings) |
| **Sudden battery drop** | the charge falls 8% or more between readings while the charger is connected |

## Features

- **Live readings** – charge %, charging state, charge / discharge rate (W), voltage, time to full or time left
- **Battery health** – full-charge capacity vs design capacity, shown as a gauge
- **Capacity** – design, full-charge and remaining capacity (mWh / Wh)
- **Device info** – model, manufacturer, serial number, chemistry, cycle count (when the firmware exposes them)
- **Pinnable overlay** – stays on top, see-through background, compact view, click-through (like a pinned Xbox Game Bar widget)
- **Resizable** – drag the corner grip or use Ctrl + mouse wheel; normal window and overlay keep separate sizes
- **Tray icon** – battery with the live percentage inside it and a charging bolt; menu for display mode, size presets, pin toggle
- **Alerts** – full (99%, unplug), low (30%, plug in) and sudden-drop notifications, each shown once
- **CSV log** – every reading is appended to `BatteryPulse.csv` beside the EXE
- Dark / light theme, session history graph, portable (no registry, no admin rights)

## Shortcuts

| Action | How |
|---|---|
| Pin / unpin overlay | `Ctrl + Shift + B` (global), the pin button, or tray menu → **Pin overlay** |
| Resize | Drag the bottom-right grip, `Ctrl` + mouse wheel, tray menu → **Window / Overlay size**, or Settings |
| Move | Drag the title bar (before pinning when click-through is on); the window starts in the bottom-right corner above the taskbar |
| Close to tray | ✕ button – the app keeps monitoring; tray menu → **Exit** to quit |

## Install

Download `BatteryPulse.exe` from the [latest release](../../releases/latest) and run it from any writable folder (settings and the CSV log are saved beside it). Windows SmartScreen may warn about an unsigned app the first time – choose **More info → Run anyway**.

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

Copyright (c) 2026 kamalesh. Released under the [MIT License](LICENSE).

You are free to use, change and share this code, including in commercial projects, as long as you **keep the copyright notice and the MIT license text** in your copy (every source file carries this header). A link back to this repository is appreciated.
