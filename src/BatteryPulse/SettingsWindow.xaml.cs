// BatteryPulse - Windows battery dashboard
// Copyright (c) 2026 kamalesh - https://github.com/kamalesh1145/BatteryPulse
// Licensed under the MIT License. See the LICENSE file in the project root.
// SPDX-License-Identifier: MIT

using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
namespace BatteryPulse;

public partial class SettingsWindow : Window
{
    static readonly (string Code, string Name)[] Languages =
    {
        ("auto", "Auto (system)"), ("en", "English"), ("hi", "हिन्दी"), ("ta", "தமிழ்"), ("te", "తెలుగు"),
        ("bn", "বাংলা"), ("mr", "मराठी"), ("gu", "ગુજરાતી"), ("kn", "ಕನ್ನಡ"), ("ml", "മലയാളം"),
        ("pa", "ਪੰਜਾਬੀ"), ("ur", "اردو"), ("id", "Bahasa Indonesia"), ("fr", "Français"),
    };

    public PulseSettings Settings { get; private set; }

    public SettingsWindow(PulseSettings current)
    {
        InitializeComponent();
        Settings = JsonSerializer.Deserialize<PulseSettings>(JsonSerializer.Serialize(current))!;

        foreach (var (code, name) in Languages) LanguageBox.Items.Add(new ComboBoxItem { Content = name, Tag = code });
        LanguageBox.SelectedIndex = Math.Max(0, Array.FindIndex(Languages, l => l.Code == current.Language));
        foreach (TrayMode mode in Enum.GetValues<TrayMode>()) TrayBox.Items.Add(mode);
        TrayBox.SelectedItem = current.TrayMode;
        PollBox.Text = current.PollSeconds.ToString();
        ThresholdBox.Text = current.LowThreshold.ToString();
        DarkBox.IsChecked = current.DarkTheme;
        NotifyBox.IsChecked = current.Notifications;
        FullBox.IsChecked = current.FullChargeAlert;
        MinimizedBox.IsChecked = current.StartMinimized;
        OpacitySlider.Value = Math.Round(current.OverlayOpacity * 100);
        ClickThroughBox.IsChecked = current.OverlayClickThrough;
        NormalSizeSlider.Value = Math.Round(current.NormalScale * 100 / 5) * 5;
        OverlaySizeSlider.Value = Math.Round(current.OverlayScale * 100 / 5) * 5;
        var version = System.Reflection.Assembly.GetExecutingAssembly().GetName().Version;
        AboutText.Text = $"BatteryPulse v{version?.ToString(3)}\nCopyright (c) 2026 kamalesh. Released under the MIT License.";
        NormalSizeText.Text = $"{NormalSizeSlider.Value:0}%";
        OverlaySizeText.Text = $"{OverlaySizeSlider.Value:0}%";
    }

    void Opacity_Changed(object s, RoutedPropertyChangedEventArgs<double> e) => OpacityText.Text = $"{e.NewValue:0}%";
    void NormalSize_Changed(object s, RoutedPropertyChangedEventArgs<double> e) { if (NormalSizeText != null) NormalSizeText.Text = $"{e.NewValue:0}%"; }
    void OverlaySize_Changed(object s, RoutedPropertyChangedEventArgs<double> e) { if (OverlaySizeText != null) OverlaySizeText.Text = $"{e.NewValue:0}%"; }

    void Save_Click(object sender, RoutedEventArgs e)
    {
        if (!int.TryParse(PollBox.Text, out int sec) || sec < 3 || sec > 60) { MessageBox.Show("Sampling interval must be between 3 and 60 seconds."); return; }
        if (!int.TryParse(ThresholdBox.Text, out int low) || low < 5 || low > 50) { MessageBox.Show("Low threshold must be 5 to 50 percent."); return; }
        Settings.PollSeconds = sec;
        Settings.LowThreshold = low;
        Settings.Language = (LanguageBox.SelectedItem as ComboBoxItem)?.Tag?.ToString() ?? "auto";
        Settings.TrayMode = (TrayMode)(TrayBox.SelectedItem ?? TrayMode.Percent);
        Settings.DarkTheme = DarkBox.IsChecked == true;
        Settings.Notifications = NotifyBox.IsChecked == true;
        Settings.FullChargeAlert = FullBox.IsChecked == true;
        Settings.StartMinimized = MinimizedBox.IsChecked == true;
        Settings.OverlayOpacity = OpacitySlider.Value / 100d;
        Settings.OverlayClickThrough = ClickThroughBox.IsChecked == true;
        Settings.NormalScale = NormalSizeSlider.Value / 100d;
        Settings.OverlayScale = OverlaySizeSlider.Value / 100d;
        DialogResult = true;
    }

    void Cancel_Click(object sender, RoutedEventArgs e) => DialogResult = false;

    void Link_Navigate(object sender, System.Windows.Navigation.RequestNavigateEventArgs e)
    {
        try { System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(e.Uri.AbsoluteUri) { UseShellExecute = true }); } catch { }
        e.Handled = true;
    }
}
