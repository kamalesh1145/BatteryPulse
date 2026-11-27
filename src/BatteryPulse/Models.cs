// BatteryPulse - Windows battery dashboard
// Copyright (c) 2026 kamalesh - https://github.com/kamalesh1145/BatteryPulse
// Licensed under the MIT License. See the LICENSE file in the project root.
// SPDX-License-Identifier: MIT

namespace BatteryPulse;
public enum TrayMode { Percent, Watts, MilliWattHours }
public class PulseSettings
{
    public string Language { get; set; } = "auto";
    public bool DarkTheme { get; set; } = true;
    public TrayMode TrayMode { get; set; } = TrayMode.Percent;
    public int PollSeconds { get; set; } = 10;
    public int LowThreshold { get; set; } = 30;
    public bool Notifications { get; set; } = true;
    public bool FullChargeAlert { get; set; } = true;   // "unplug the charger" at 99%+ while charging
    public int FullThreshold { get; set; } = 99;
    public bool StartMinimized { get; set; } = false;
    // Overlay (pinned) mode, like a pinned Game Bar widget
    public bool Pinned { get; set; } = false;
    public double OverlayOpacity { get; set; } = 0.55;
    public bool OverlayClickThrough { get; set; } = true;
    public double NormalScale { get; set; } = 1.0;   // size of the normal window
    public double OverlayScale { get; set; } = 0.65; // size of the pinned overlay
    public double? WinLeft { get; set; }
    public double? WinTop { get; set; }
}
public class BatteryReading { public DateTime Timestamp {get;set;}=DateTime.Now; public int? Percent {get;set;} public bool AC {get;set;} public string State {get;set;}="Unknown"; public double? Voltage {get;set;} public double? Watts {get;set;} public long? RemainingMWh {get;set;} public long? DesignMWh {get;set;} public long? FullMWh {get;set;} public double? Health {get;set;} public int? Cycles {get;set;} public string Manufacturer {get;set;}="N/A"; public string Model {get;set;}="N/A"; public string Serial {get;set;}="N/A"; public string Chemistry {get;set;}="N/A"; public TimeSpan? RemainingTime {get;set;} public TimeSpan? FullTime {get;set;} }
