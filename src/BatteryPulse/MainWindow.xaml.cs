// BatteryPulse - Windows battery dashboard
// Copyright (c) 2026 kamalesh - https://github.com/kamalesh1145/BatteryPulse
// Licensed under the MIT License. See the LICENSE file in the project root.
// SPDX-License-Identifier: MIT

using System.Runtime.InteropServices;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using System.Windows.Threading;
using File = System.IO.File;
using Forms = System.Windows.Forms;
using SD = System.Drawing;

namespace BatteryPulse;

public partial class MainWindow : Window
{
    const string Green = "#22C55E", Orange = "#F59E0B", Red = "#EF4444", Grey = "#8B95A5";
    const double GaugeSize = 110, GaugeThickness = 10;
    const int HotkeyId = 0xB7, WM_HOTKEY = 0x0312, MOD_SHIFT = 0x4, MOD_CONTROL = 0x2, MOD_NOREPEAT = 0x4000, VK_B = 0x42;
    const int GWL_EXSTYLE = -20, WS_EX_TRANSPARENT = 0x20;

    // dark, light
    static readonly Dictionary<string, (string Dark, string Light)> Palette = new()
    {
        ["WinBg"] = ("#101418", "#F4F6F9"),
        ["CardBg"] = ("#181D24", "#FFFFFF"),
        ["CardLine"] = ("#262C35", "#E2E8F0"),
        ["Text"] = ("#F1F5F9", "#0F172A"),
        ["Muted"] = ("#8B95A5", "#64748B"),
        ["Track"] = ("#2A313B", "#E2E8F0"),
        ["Accent"] = ("#5B8DEF", "#2563EB"),
    };

    readonly BatteryService batteryService = new();
    readonly DispatcherTimer timer = new();
    readonly List<BatteryReading> history = new();
    readonly System.Windows.Shell.TaskbarItemInfo taskbarInfo = new();
    readonly string settingsPath = System.IO.Path.Combine(AppContext.BaseDirectory, "BatteryPulse.settings.json");
    readonly string csvPath = System.IO.Path.Combine(AppContext.BaseDirectory, "BatteryPulse.csv");

    PulseSettings settings = new();
    BatteryReading? latest;
    Forms.NotifyIcon? tray;
    Forms.ToolStripMenuItem? pinMenuItem;
    IntPtr hwnd;
    int priorPercent = -1;
    bool lowAlerted;

    public MainWindow()
    {
        InitializeComponent();
        LoadSettings();
        TaskbarItemInfo = taskbarInfo;
        bool hasSavedPosition = settings.WinLeft is double l && settings.WinTop is double t && OnScreen(l, t);
        if (hasSavedPosition) { Left = settings.WinLeft!.Value; Top = settings.WinTop!.Value; }
        ChargeTrack.Data = Arc(1);
        HealthTrack.Data = Arc(1);
        ApplyTheme();
        ApplyScale();
        InitTray();
        timer.Interval = TimeSpan.FromSeconds(Math.Clamp(settings.PollSeconds, 3, 60));
        timer.Tick += (_, _) => RefreshBattery();
        Loaded += (_, _) =>
        {
            RefreshBattery();
            timer.Start();
            if (settings.Pinned) SetPinned(true, false);
        };
        // place the window once its real size is known (first render)
        ContentRendered += (_, _) =>
        {
            if (hasSavedPosition) KeepOnScreen(); else DockBottomRight();
            if (!settings.Pinned && settings.StartMinimized) Hide();
        };
        SizeChanged += KeepBottomRightAnchored;
        StateChanged += (_, _) =>
        {
            // a fixed-size dashboard should never maximize (it used to jump off-screen)
            if (WindowState == WindowState.Maximized) WindowState = WindowState.Normal;
            if (WindowState == WindowState.Normal) Dispatcher.BeginInvoke(KeepOnScreen, DispatcherPriority.Background);
        };
    }

    // ---------- placement: bottom-right, a little above the taskbar ----------
    const double EdgeMargin = 16;

    void DockBottomRight()
    {
        var wa = SystemParameters.WorkArea; // primary monitor, excluding the taskbar
        Left = wa.Right - ActualWidth - EdgeMargin;
        Top = wa.Bottom - ActualHeight - EdgeMargin;
        SaveSettings();
    }

    // when the height/width changes (pin, unpin, resize) keep the bottom-right corner where it was
    void KeepBottomRightAnchored(object s, SizeChangedEventArgs e)
    {
        if (!IsLoaded || WindowState != WindowState.Normal || e.PreviousSize.Width < 1 || e.PreviousSize.Height < 1) return;
        if (e.WidthChanged) Left += e.PreviousSize.Width - e.NewSize.Width;
        if (e.HeightChanged) Top += e.PreviousSize.Height - e.NewSize.Height;
        KeepOnScreen();
    }

    // pull the window fully inside the work area of the monitor it is (mostly) on
    void KeepOnScreen()
    {
        if (hwnd == IntPtr.Zero || WindowState != WindowState.Normal) return;
        var src = PresentationSource.FromVisual(this);
        if (src?.CompositionTarget == null) return;
        var toDip = src.CompositionTarget.TransformFromDevice;
        var toPx = src.CompositionTarget.TransformToDevice;
        var tl = toPx.Transform(new Point(Left, Top));
        var br = toPx.Transform(new Point(Left + ActualWidth, Top + ActualHeight));
        var screen = Forms.Screen.FromRectangle(SD.Rectangle.FromLTRB((int)tl.X, (int)tl.Y, (int)br.X, (int)br.Y));
        var w = screen.WorkingArea;
        var waTl = toDip.Transform(new Point(w.Left, w.Top));
        var waBr = toDip.Transform(new Point(w.Right, w.Bottom));
        double left = Math.Min(Left, waBr.X - ActualWidth - EdgeMargin);
        double top = Math.Min(Top, waBr.Y - ActualHeight - EdgeMargin);
        left = Math.Max(left, waTl.X + EdgeMargin);
        top = Math.Max(top, waTl.Y + EdgeMargin);
        if (Math.Abs(left - Left) > 0.5) Left = left;
        if (Math.Abs(top - Top) > 0.5) Top = top;
    }

    // ---------- reading + display ----------
    void RefreshBattery()
    {
        BatteryReading r;
        try { r = batteryService.Read(); }
        catch { FooterText.Text = "Sensor readings unavailable on this device"; return; }
        latest = r;
        ShowReading(r);
        Notify(r);
        history.Add(r);
        if (history.Count > 360) history.RemoveAt(0);
        DrawGraph();
        UpdateTray(r);
        Log(r);
    }

    void ShowReading(BatteryReading r)
    {
        StateLabel.Text = r.State;
        StateDot.Fill = Paint(r.State switch
        {
            "Charging" or "Fully charged" => Green,
            "Discharging" => Orange,
            "Low" or "Critical" => Red,
            _ => Grey
        });
        DeviceLine.Text = $"{r.Model}  ·  {r.Manufacturer}  ·  SN {r.Serial}";

        SetGauge(ChargeArc, ChargeValue, r.Percent, r.Percent >= 50 ? Green : r.Percent >= 20 ? Orange : Red);
        int? health = r.Health.HasValue ? (int)Math.Round(r.Health.Value) : null;
        SetGauge(HealthArc, HealthValue, health, health >= 90 ? Green : health >= 70 ? Orange : Red);

        ChargeRateLabel.Text = Watts(r.AC ? r.Watts : 0);
        DischargeLabel.Text = Watts(r.AC ? 0 : r.Watts);

        bool full = r.State == "Fully charged" || (r.AC && r.Percent >= 100);
        TimeTitle.Text = r.AC ? "FULL IN" : "TIME LEFT";
        (TimeValue.Text, TimeUnit.Text) = full ? ("Full", "charged") : Span(r.AC ? r.FullTime : r.RemainingTime);
        VoltValue.Text = r.Voltage.HasValue ? r.Voltage.Value.ToString("0.00") : "--";
        PowerValue.Text = r.Watts.HasValue ? r.Watts.Value.ToString("0.0") : "--";

        DesignCap.Text = Cap(r.DesignMWh);
        FullCap.Text = Cap(r.FullMWh);
        RemainCap.Text = Cap(r.RemainingMWh);
        double frac = r.FullMWh > 0 && r.RemainingMWh.HasValue
            ? Math.Clamp((double)r.RemainingMWh.Value / r.FullMWh.Value, 0, 1)
            : (r.Percent ?? 0) / 100d;
        CapFillCol.Width = new GridLength(frac, GridUnitType.Star);
        CapRestCol.Width = new GridLength(1 - frac, GridUnitType.Star);

        ModelText.Text = r.Model;
        MakerText.Text = r.Manufacturer;
        SerialText.Text = r.Serial;
        ChemText.Text = Chemistry(r.Chemistry);
        CycleText.Text = r.Cycles?.ToString() ?? "N/A";

        FooterText.Text = $"Updated {DateTime.Now:HH:mm:ss}";
    }

    void SetGauge(Path arc, TextBlock text, int? value, string color)
    {
        text.Text = value?.ToString() ?? "--";
        arc.Data = Arc((value ?? 0) / 100d);
        arc.Stroke = Paint(color);
    }

    // 270-degree ring, opening at the bottom
    static Geometry Arc(double fraction)
    {
        double r = (GaugeSize - GaugeThickness) / 2, c = GaugeSize / 2, start = 135;
        double sweep = 270 * Math.Clamp(fraction, 0, 1);
        if (sweep < 0.5) return Geometry.Empty;
        Point P(double deg) { var a = deg * Math.PI / 180; return new Point(c + r * Math.Cos(a), c + r * Math.Sin(a)); }
        var g = new StreamGeometry();
        using (var ctx = g.Open())
        {
            ctx.BeginFigure(P(start), false, false);
            ctx.ArcTo(P(start + sweep), new Size(r, r), 0, sweep > 180, SweepDirection.Clockwise, true, false);
        }
        g.Freeze();
        return g;
    }

    static string Watts(double? w) => w.HasValue ? $"{w.Value:0.0} W" : "-- W";
    static string Cap(long? v) => v.HasValue ? $"{v.Value:N0} mWh  ({v.Value / 1000d:0.0} Wh)" : "N/A";
    static (string, string) Span(TimeSpan? t)
    {
        if (!t.HasValue || t.Value.TotalHours >= 48) return ("--", " ");
        if (t.Value.TotalMinutes < 60) return (((int)Math.Ceiling(t.Value.TotalMinutes)).ToString(), "minutes");
        return ($"{(int)t.Value.TotalHours}h {t.Value.Minutes:00}m", "hours");
    }
    // WMI reports chemistry as a 4-character code packed in a number (e.g. "LION")
    static string Chemistry(string raw)
    {
        if (!uint.TryParse(raw, out var n) || n == 0) return raw;
        var s = new string(BitConverter.GetBytes(n).Select(b => (char)b).Where(c => c >= 32 && c < 127).ToArray()).Trim();
        return s.Length > 0 ? s : raw;
    }
    static SolidColorBrush Paint(string hex) => new((Color)ColorConverter.ConvertFromString(hex));

    void DrawGraph()
    {
        Graph.Children.Clear();
        if (history.Count < 2 || HistoryCard.Visibility != Visibility.Visible) return;
        double w = Graph.ActualWidth, h = Graph.ActualHeight;
        if (w < 20) return;
        var pts = new PointCollection();
        for (int i = 0; i < history.Count; i++)
            pts.Add(new Point(w * i / (history.Count - 1), h - 3 - Math.Clamp(history[i].Percent ?? 0, 0, 100) / 100d * (h - 6)));
        Graph.Children.Add(new Polyline { Points = pts, Stroke = Paint(Green), StrokeThickness = 2, StrokeLineJoin = PenLineJoin.Round });
    }
    void Graph_SizeChanged(object s, SizeChangedEventArgs e) => DrawGraph();

    // Each alert fires once, then stays quiet until the battery has clearly moved away
    // from that level again (no repeated notifications every poll).
    bool fullAlerted, dropAlerted;
    void Notify(BatteryReading r)
    {
        int? p = r.Percent;
        if (settings.Notifications && tray != null && p.HasValue)
        {
            // Full: unplug to protect battery health
            if (settings.FullChargeAlert && r.AC && p >= settings.FullThreshold && !fullAlerted)
            {
                tray.ShowBalloonTip(6000, $"Battery full ({p}%)",
                    "Unplug the charger. Keeping the battery at 100% on the charger wears it out faster.", Forms.ToolTipIcon.Info);
                fullAlerted = true;
            }
            if (!r.AC || p < settings.FullThreshold - 5) fullAlerted = false;

            // Low: plug in
            if (!r.AC && p <= settings.LowThreshold && !lowAlerted)
            {
                tray.ShowBalloonTip(6000, $"Battery low ({p}%)",
                    $"Battery is at or below {settings.LowThreshold}%. Plug in the charger.", Forms.ToolTipIcon.Warning);
                lowAlerted = true;
            }
            if (r.AC || p > settings.LowThreshold + 5) lowAlerted = false;

            // Sudden drop while the charger is connected (charger or battery problem)
            if (priorPercent >= 0 && r.AC && priorPercent - p >= 8 && !dropAlerted)
            {
                tray.ShowBalloonTip(5000, "Sudden battery drop",
                    $"Dropped from {priorPercent}% to {p}% while the charger is connected.", Forms.ToolTipIcon.Warning);
                dropAlerted = true;
            }
            if (!r.AC) dropAlerted = false;
        }
        priorPercent = p ?? priorPercent;
    }

    // ---------- theme + overlay ----------
    void ApplyTheme()
    {
        double op = settings.Pinned ? Math.Clamp(settings.OverlayOpacity, 0.1, 1) : 1;
        foreach (var (key, (dark, light)) in Palette)
        {
            var c = (Color)ColorConverter.ConvertFromString(settings.DarkTheme ? dark : light);
            if (key is "WinBg" or "CardBg" or "CardLine") c.A = (byte)(255 * op);
            Resources[key] = new SolidColorBrush(c);
        }
        // keep text readable over whatever is behind a see-through overlay
        Body.Effect = settings.Pinned && op < 0.9
            ? new DropShadowEffect { ShadowDepth = 0, BlurRadius = 6, Opacity = 0.9, Color = settings.DarkTheme ? Colors.Black : Colors.White }
            : null;
    }

    // ---------- size (scales the whole dashboard; separate for normal and pinned) ----------
    const double MinScale = 0.4, MaxScale = 2.0;
    double CurrentScale => settings.Pinned ? settings.OverlayScale : settings.NormalScale;

    void SetScale(double scale, bool save = true)
    {
        scale = Math.Round(Math.Clamp(scale, MinScale, MaxScale), 3);
        if (settings.Pinned) settings.OverlayScale = scale; else settings.NormalScale = scale;
        ApplyScale();
        if (save) SaveSettings();
    }

    void ApplyScale()
    {
        double s = Math.Clamp(CurrentScale, MinScale, MaxScale);
        Zoom.ScaleX = s;
        Zoom.ScaleY = s;
        UpdateSizeMenu();
    }

    void Grip_DragDelta(object s, System.Windows.Controls.Primitives.DragDeltaEventArgs e)
    {
        // deltas are in unscaled units; grow by whichever direction moved more
        double rx = 1 + e.HorizontalChange / Root.ActualWidth;
        double ry = 1 + e.VerticalChange / Root.ActualHeight;
        double r = Math.Abs(rx - 1) > Math.Abs(ry - 1) ? rx : ry;
        SetScale(CurrentScale * r, save: false);
    }
    void Grip_DragCompleted(object s, System.Windows.Controls.Primitives.DragCompletedEventArgs e) => SaveSettings();

    void Window_MouseWheel(object s, MouseWheelEventArgs e)
    {
        if ((Keyboard.Modifiers & ModifierKeys.Control) == 0) return;
        SetScale(CurrentScale * (e.Delta > 0 ? 1.1 : 1 / 1.1));
        e.Handled = true;
    }

    Forms.ToolStripMenuItem? sizeMenu;
    static readonly int[] SizePresets = { 50, 65, 75, 90, 100, 125, 150, 175, 200 };
    void UpdateSizeMenu()
    {
        if (sizeMenu == null) return;
        int cur = (int)Math.Round(CurrentScale * 100);
        sizeMenu.Text = settings.Pinned ? "Overlay size" : "Window size";
        foreach (Forms.ToolStripMenuItem item in sizeMenu.DropDownItems)
            item.Checked = (int)item.Tag! == cur;
    }

    void TogglePin() => SetPinned(!settings.Pinned, true);

    void SetPinned(bool on, bool announce)
    {
        settings.Pinned = on;
        if (on && !IsVisible) Show();
        if (WindowState == WindowState.Minimized) WindowState = WindowState.Normal;
        Topmost = on;
        ShowInTaskbar = !on;

        var full = on ? Visibility.Collapsed : Visibility.Visible;
        foreach (UIElement el in new UIElement[] { DeviceLine, ForecastCard, CapacityCard, HistoryCard, DeviceCard, Footer, SettingsBtn, MinBtn, CloseBtn })
            el.Visibility = full;
        PinBtn.Visibility = on && settings.OverlayClickThrough ? Visibility.Collapsed : Visibility.Visible;
        Grip.Visibility = PinBtn.Visibility;
        ApplyScale();
        PinBtn.Content = on ? "" : "";
        PinBtn.ToolTip = on ? "Unpin overlay (Ctrl+Shift+B)" : "Pin as overlay (Ctrl+Shift+B)";

        ApplyTheme();
        SetClickThrough(on && settings.OverlayClickThrough);
        if (pinMenuItem != null) pinMenuItem.Checked = on;
        SaveSettings();
        if (announce && on)
            tray?.ShowBalloonTip(2500, "BatteryPulse",
                settings.OverlayClickThrough ? "Overlay pinned. Press Ctrl+Shift+B to unpin." : "Overlay pinned.",
                Forms.ToolTipIcon.Info);
    }

    void SetClickThrough(bool on)
    {
        if (hwnd == IntPtr.Zero) return;
        int ex = GetWindowLong(hwnd, GWL_EXSTYLE);
        SetWindowLong(hwnd, GWL_EXSTYLE, on ? ex | WS_EX_TRANSPARENT : ex & ~WS_EX_TRANSPARENT);
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        hwnd = new WindowInteropHelper(this).Handle;
        HwndSource.FromHwnd(hwnd)?.AddHook(WndProc);
        RegisterHotKey(hwnd, HotkeyId, MOD_CONTROL | MOD_SHIFT | MOD_NOREPEAT, VK_B);
    }

    IntPtr WndProc(IntPtr h, int msg, IntPtr w, IntPtr l, ref bool handled)
    {
        if (msg == WM_HOTKEY && w.ToInt32() == HotkeyId) { TogglePin(); handled = true; }
        return IntPtr.Zero;
    }

    // ---------- window buttons ----------
    void Header_MouseDown(object s, MouseButtonEventArgs e)
    {
        if (e.ButtonState != MouseButtonState.Pressed) return;
        DragMove();          // returns when the mouse is released
        KeepOnScreen();
        SaveSettings();
    }
    void Pin_Click(object s, RoutedEventArgs e) => TogglePin();
    void Min_Click(object s, RoutedEventArgs e) => WindowState = WindowState.Minimized;
    void Hide_Click(object s, RoutedEventArgs e) => MinimizeToTray();

    void Settings_Click(object s, RoutedEventArgs e)
    {
        var w = new SettingsWindow(settings) { Owner = this };
        if (w.ShowDialog() != true) return;
        settings = w.Settings;
        timer.Interval = TimeSpan.FromSeconds(Math.Clamp(settings.PollSeconds, 3, 60));
        ApplyTheme();
        ApplyScale();
        SaveSettings();
        RefreshBattery();
    }

    void OpenCsv_Click(object s, MouseButtonEventArgs e)
    {
        if (!File.Exists(csvPath)) { MessageBox.Show("No readings logged yet.\n" + csvPath); return; }
        try { System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("explorer.exe", $"/select,\"{csvPath}\"") { UseShellExecute = true }); }
        catch { MessageBox.Show(csvPath); }
    }

    void MinimizeToTray()
    {
        Hide();
        tray?.ShowBalloonTip(1200, "BatteryPulse", "Monitoring continues in tray", Forms.ToolTipIcon.Info);
    }

    void ShowMain()
    {
        if (settings.Pinned) SetPinned(false, false);
        Show();
        WindowState = WindowState.Normal;
        Activate();
    }

    // ---------- tray ----------
    void InitTray()
    {
        tray = new Forms.NotifyIcon
        {
            Visible = true,
            Text = "BatteryPulse",
            Icon = SD.Icon.ExtractAssociatedIcon(Environment.ProcessPath!) ?? SD.SystemIcons.Application
        };
        var m = new Forms.ContextMenuStrip();
        m.Items.Add("Show BatteryPulse", null, (_, _) => ShowMain());
        pinMenuItem = new Forms.ToolStripMenuItem("Pin overlay", null, (_, _) => TogglePin())
        {
            ShortcutKeyDisplayString = "Ctrl+Shift+B",
            Checked = settings.Pinned
        };
        m.Items.Add(pinMenuItem);
        var sub = new Forms.ToolStripMenuItem("Tray display");
        foreach (TrayMode mode in Enum.GetValues<TrayMode>())
            sub.DropDownItems.Add(mode.ToString(), null, (_, _) => { settings.TrayMode = mode; SaveSettings(); if (latest != null) UpdateTray(latest); });
        m.Items.Add(sub);
        sizeMenu = new Forms.ToolStripMenuItem("Window size");
        foreach (int pct in SizePresets)
            sizeMenu.DropDownItems.Add(new Forms.ToolStripMenuItem($"{pct}%", null, (_, _) => SetScale(pct / 100d)) { Tag = pct });
        m.Items.Add(sizeMenu);
        UpdateSizeMenu();
        m.Items.Add(new Forms.ToolStripSeparator());
        m.Items.Add("Exit", null, (_, _) => Application.Current.Shutdown());
        tray.ContextMenuStrip = m;
        tray.DoubleClick += (_, _) => ShowMain();
    }

    void UpdateTray(BatteryReading r)
    {
        if (tray == null) return;
        taskbarInfo.Overlay = MakeTaskbarBadge(r.Percent);
        taskbarInfo.Description = $"Battery {r.Percent}%";
        var label = settings.TrayMode switch
        {
            TrayMode.Percent => $"{r.Percent}%",
            TrayMode.Watts => r.Watts.HasValue ? $"{r.Watts:0.0}W" : "--W",
            _ => r.RemainingMWh.HasValue ? $"{r.RemainingMWh}mWh" : "--mWh"
        };
        tray.Text = $"BatteryPulse {label}";
        var old = tray.Icon;
        tray.Icon = MakeIcon(r.Percent ?? 0, r.AC, settings.TrayMode == TrayMode.Percent);
        old?.Dispose();
    }

    // Tray icon in the app-logo style: battery outline, fill = charge level,
    // green bolt at the top centre while charging (like the Windows battery icon)
    static SD.Icon MakeIcon(int p, bool charging, bool showNumber)
    {
        p = Math.Clamp(p, 0, 100);
        bool lightTaskbar = TaskbarIsLight();
        var outline = lightTaskbar ? SD.Color.FromArgb(30, 35, 45) : SD.Color.FromArgb(241, 245, 249);
        var rim = lightTaskbar ? SD.Color.FromArgb(243, 243, 243) : SD.Color.FromArgb(11, 18, 32);
        var green = SD.Color.FromArgb(52, 199, 89);
        var level = charging || p > 30 ? green : p > 15 ? SD.Color.FromArgb(245, 158, 11) : SD.Color.FromArgb(239, 68, 68);

        using var bmp = new SD.Bitmap(32, 32);
        using (var g = SD.Graphics.FromImage(bmp))
        {
            g.SmoothingMode = SD.Drawing2D.SmoothingMode.AntiAlias;
            g.Clear(SD.Color.Transparent);
            if (showNumber)
            {
                // Battery fills the icon with the percentage written inside it
                using var pen = new SD.Pen(outline, 2f);
                using (var body = RoundRect(1f, 8f, 27f, 21f, 4f)) g.DrawPath(pen, body);
                using (var nub = RoundRect(28.6f, 14f, 2.6f, 9f, 1f)) using (var b = new SD.SolidBrush(outline)) g.FillPath(b, nub);
                float fw = 23f * p / 100f;
                if (fw > 0.8f)
                    using (var fillPath = RoundRect(3f, 10f, Math.Max(fw, 2f), 17f, 2.5f))
                    using (var b = new SD.SolidBrush(SD.Color.FromArgb(150, level))) g.FillPath(b, fillPath);
                var text = p.ToString();
                using var path = new SD.Drawing2D.GraphicsPath();
                using var family = new SD.FontFamily("Segoe UI");
                float em = text.Length >= 3 ? 13f : 17f;
                path.AddString(text, family, (int)SD.FontStyle.Bold, em, new SD.PointF(0, 0), SD.StringFormat.GenericTypographic);
                var bounds = path.GetBounds();
                using (var m = new SD.Drawing2D.Matrix())
                {
                    m.Translate(14.5f - (bounds.X + bounds.Width / 2), 18.5f - (bounds.Y + bounds.Height / 2));
                    path.Transform(m);
                }
                using (var halo = new SD.Pen(rim, 2.6f) { LineJoin = SD.Drawing2D.LineJoin.Round }) g.DrawPath(halo, path);
                using (var tb = new SD.SolidBrush(outline)) g.FillPath(tb, path);
            }
            else
            {
                using var pen = new SD.Pen(outline, 2.4f);
                using (var body = RoundRect(1.5f, 10f, 25f, 15f, 4f)) g.DrawPath(pen, body);
                using (var nub = RoundRect(27.6f, 14.5f, 3f, 6f, 1.2f)) using (var b = new SD.SolidBrush(outline)) g.FillPath(b, nub);
                float w = 19f * p / 100f;
                if (w > 0.8f)
                    using (var fillPath = RoundRect(4.5f, 13f, Math.Max(w, 2.5f), 9f, 2f)) using (var b = new SD.SolidBrush(level)) g.FillPath(b, fillPath);
            }
            if (charging)
            {
                float cx = 14.5f, cy = showNumber ? 4.5f : 11f, k = showNumber ? 0.036f : 0.05f;
                var bolt = new[]
                {
                    new SD.PointF(cx + 45 * k, cy - 175 * k), new SD.PointF(cx - 120 * k, cy + 30 * k), new SD.PointF(cx - 20 * k, cy + 30 * k),
                    new SD.PointF(cx - 45 * k, cy + 175 * k), new SD.PointF(cx + 120 * k, cy - 30 * k), new SD.PointF(cx + 20 * k, cy - 30 * k)
                };
                using var rimPen = new SD.Pen(rim, 3.2f) { LineJoin = SD.Drawing2D.LineJoin.Round };
                g.DrawPolygon(rimPen, bolt);
                using var boltBrush = new SD.SolidBrush(green);
                g.FillPolygon(boltBrush, bolt);
            }
        }
        var ptr = bmp.GetHicon();
        var copy = (SD.Icon)SD.Icon.FromHandle(ptr).Clone();
        DestroyIcon(ptr);
        return copy;
    }

    static SD.Drawing2D.GraphicsPath RoundRect(float x, float y, float w, float h, float r)
    {
        var path = new SD.Drawing2D.GraphicsPath();
        float d = Math.Min(r * 2, Math.Min(w, h));
        path.AddArc(x, y, d, d, 180, 90);
        path.AddArc(x + w - d, y, d, d, 270, 90);
        path.AddArc(x + w - d, y + h - d, d, d, 0, 90);
        path.AddArc(x, y + h - d, d, d, 90, 90);
        path.CloseFigure();
        return path;
    }

    static bool TaskbarIsLight()
    {
        try
        {
            using var key = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize");
            return key?.GetValue("SystemUsesLightTheme") is int v && v == 1;
        }
        catch { return false; }
    }

    ImageSource? MakeTaskbarBadge(int? percent)
    {
        if (!percent.HasValue) return null;
        int p = Math.Clamp(percent.Value, 0, 100);
        var dv = new DrawingVisual();
        using (var dc = dv.RenderOpen())
        {
            dc.DrawEllipse(Paint(p >= 50 ? Green : p >= 20 ? Orange : Red), null, new Point(16, 16), 15, 15);
            var text = new FormattedText(p + "%", System.Globalization.CultureInfo.InvariantCulture, FlowDirection.LeftToRight,
                new Typeface("Segoe UI"), 10, Brushes.White, VisualTreeHelper.GetDpi(this).PixelsPerDip);
            dc.DrawText(text, new Point(16 - text.Width / 2, 16 - text.Height / 2));
        }
        var bmp = new RenderTargetBitmap(32, 32, 96, 96, PixelFormats.Pbgra32);
        bmp.Render(dv);
        bmp.Freeze();
        return bmp;
    }

    // ---------- persistence ----------
    void LoadSettings()
    {
        try { if (File.Exists(settingsPath)) settings = JsonSerializer.Deserialize<PulseSettings>(File.ReadAllText(settingsPath)) ?? new(); }
        catch { settings = new(); }
    }

    void SaveSettings()
    {
        // (-10000 is the off-screen start position used until the window is placed)
        if (IsLoaded && WindowState == WindowState.Normal && Left > -9000) { settings.WinLeft = Left; settings.WinTop = Top; }
        try { File.WriteAllText(settingsPath, JsonSerializer.Serialize(settings, new JsonSerializerOptions { WriteIndented = true })); } catch { }
    }

    static bool OnScreen(double x, double y) =>
        x >= SystemParameters.VirtualScreenLeft - 50 && y >= SystemParameters.VirtualScreenTop - 10 &&
        x < SystemParameters.VirtualScreenLeft + SystemParameters.VirtualScreenWidth - 100 &&
        y < SystemParameters.VirtualScreenTop + SystemParameters.VirtualScreenHeight - 60;

    void Log(BatteryReading r)
    {
        try
        {
            if (!File.Exists(csvPath))
                File.WriteAllText(csvPath, "Timestamp,Percent,AC,State,Watts,Voltage,Remaining_mWh,Design_mWh,Full_mWh,Health,Cycles,Manufacturer,Model,Serial,Chemistry\n");
            var fields = new object?[] { r.Timestamp.ToString("yyyy-MM-dd HH:mm:ss"), r.Percent, r.AC, r.State, r.Watts, r.Voltage, r.RemainingMWh, r.DesignMWh, r.FullMWh, r.Health, r.Cycles, r.Manufacturer, r.Model, r.Serial, r.Chemistry };
            File.AppendAllText(csvPath, string.Join(",", fields.Select(Csv)) + "\n");
        }
        catch { }
    }
    static string Csv(object? v) => "\"" + (v?.ToString() ?? "").Replace("\"", "\"\"") + "\"";

    protected override void OnClosed(EventArgs e)
    {
        timer.Stop();
        SaveSettings();
        if (hwnd != IntPtr.Zero) UnregisterHotKey(hwnd, HotkeyId);
        if (tray != null) { tray.Visible = false; tray.Dispose(); }
        base.OnClosed(e);
    }

    [DllImport("user32.dll")] static extern bool DestroyIcon(IntPtr h);
    [DllImport("user32.dll")] static extern bool RegisterHotKey(IntPtr hWnd, int id, int mods, int vk);
    [DllImport("user32.dll")] static extern bool UnregisterHotKey(IntPtr hWnd, int id);
    [DllImport("user32.dll")] static extern int GetWindowLong(IntPtr hWnd, int index);
    [DllImport("user32.dll")] static extern int SetWindowLong(IntPtr hWnd, int index, int value);
}
