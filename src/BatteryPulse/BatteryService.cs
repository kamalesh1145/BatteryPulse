// BatteryPulse - Windows battery dashboard
// Copyright (c) 2026 kamalesh - https://github.com/kamalesh1145/BatteryPulse
// Licensed under the MIT License. See the LICENSE file in the project root.
// SPDX-License-Identifier: MIT

using System.Management;
using System.Runtime.InteropServices;
namespace BatteryPulse;
public class BatteryService {
 [DllImport("kernel32.dll")] static extern bool GetSystemPowerStatus(out PowerStatus s);
 [StructLayout(LayoutKind.Sequential)] struct PowerStatus { public byte ACLine,BatteryFlag,Percent,Reserved; public uint LifeSeconds,FullLifeSeconds; }
 static double? MwToW(double? n)=>n.HasValue&&n.Value>0?n.Value/1000d:null;
 public BatteryReading Read(){var r=new BatteryReading(); if(GetSystemPowerStatus(out var ps)){r.AC=ps.ACLine==1;if(ps.Percent!=255)r.Percent=ps.Percent;if(ps.LifeSeconds!=uint.MaxValue&&ps.LifeSeconds>0)r.RemainingTime=TimeSpan.FromSeconds(ps.LifeSeconds);}
  try{using var q=new ManagementObjectSearcher("SELECT * FROM Win32_Battery");foreach(ManagementObject b in q.Get()){r.Percent??=TryInt(b["EstimatedChargeRemaining"]);var code=TryInt(b["BatteryStatus"])??0;r.State=code switch{2 or 6 or 7 or 8 or 9=>"Charging",1=>"Discharging",3=>"Fully charged",4=>"Low",5=>"Critical",_=>"Unknown"};r.DesignMWh=TryLong(b["DesignCapacity"]);r.FullMWh=TryLong(b["FullChargeCapacity"]);break;}}catch{}
  try{using var q=new ManagementObjectSearcher(@"root\WMI","SELECT * FROM BatteryStatus");foreach(ManagementObject b in q.Get()){r.Voltage=TryDouble(b["Voltage"]) is double v?v/1000d:null;r.RemainingMWh=TryLong(b["RemainingCapacity"]);var charge=MwToW(TryDouble(b["ChargeRate"]));var discharge=MwToW(TryDouble(b["DischargeRate"]));r.Watts=r.AC?charge??discharge:discharge??charge;break;}}catch{}
  try{using var q=new ManagementObjectSearcher(@"root\WMI","SELECT * FROM BatteryFullChargedCapacity");foreach(ManagementObject b in q.Get()){var full=TryLong(b["FullChargedCapacity"]);if(full>0)r.FullMWh??=full;break;}}catch{}
  try{using var q=new ManagementObjectSearcher(@"root\WMI","SELECT * FROM BatteryStaticData");foreach(ManagementObject b in q.Get()){r.Manufacturer=b["ManufactureName"]?.ToString()?.Trim()??"N/A";r.Model=b["DeviceName"]?.ToString()?.Trim()??"N/A";r.Serial=b["SerialNumber"]?.ToString()?.Trim()??"N/A";r.Chemistry=b["Chemistry"]?.ToString()??"N/A";r.DesignMWh??=TryLong(b["DesignedCapacity"]);break;}}catch{}
  try{using var q=new ManagementObjectSearcher(@"root\WMI","SELECT * FROM BatteryCycleCount");foreach(ManagementObject b in q.Get()){r.Cycles=TryInt(b["CycleCount"]);break;}}catch{}
  if(r.DesignMWh.HasValue&&r.DesignMWh.Value>0&&r.FullMWh.HasValue&&r.FullMWh.Value>0)r.Health=Math.Round(100d*r.FullMWh!.Value/r.DesignMWh!.Value,1);
  if(r.Watts.HasValue&&r.Watts.Value>0&&r.RemainingMWh.HasValue&&r.RemainingMWh.Value>0&&!r.AC)r.RemainingTime=TimeSpan.FromMinutes(r.RemainingMWh.Value/(r.Watts.Value*1000)*60);
  if(r.Watts.HasValue&&r.Watts.Value>0&&r.AC&&r.FullMWh.HasValue&&r.RemainingMWh.HasValue&&r.FullMWh.Value>r.RemainingMWh.Value){var mins=(r.FullMWh!.Value-r.RemainingMWh!.Value)/(r.Watts.Value*1000)*60;if(mins>0&&mins<1440)r.FullTime=TimeSpan.FromMinutes(mins);}
  return r; }
 static int? TryInt(object? o){try{return o==null?null:Convert.ToInt32(o);}catch{return null;}} static long? TryLong(object? o){try{return o==null?null:Convert.ToInt64(o);}catch{return null;}} static double? TryDouble(object? o){try{return o==null?null:Convert.ToDouble(o);}catch{return null;}}
}
