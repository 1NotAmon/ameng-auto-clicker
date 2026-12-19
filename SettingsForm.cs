using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Navigation;

namespace AmonClicker;

public partial class SettingsWindow : Window
{
    private readonly AppPreferences _preferences;
    private readonly Action<bool> _preferencesChanged;
    private readonly Action _captureStarted;
    private readonly Action<bool> _captureFinished;
    private string? _captureAction;
    private Button? _captureButton;
    private bool _syncing;
    private StackPanel? _currentPage;
    private bool _motionToggleValue = true;
    private bool _preserveMotionToggleTransition;

    private Button[] PaletteButtons => [BlueSwatch, VioletSwatch, TealSwatch, GreenSwatch, RoseSwatch];

    internal SettingsWindow(
        AppPreferences preferences,
        Action<bool> preferencesChanged,
        Action captureStarted,
        Action<bool> captureFinished)
    {
        _syncing = true;
        InitializeComponent();
        MotionWindow.Attach(this);
        _preferences = preferences;
        _preferencesChanged = preferencesChanged;
        _captureStarted = captureStarted;
        _captureFinished = captureFinished;
        KeyCombo.ItemsSource = KeyCatalog.ClickKeys;
        SourceInitialized += SettingsWindow_SourceInitialized;
        Closing += SettingsWindow_Closing;
        RefreshFromPreferences();
        SelectPage("Clicking");
    }

    public void RefreshFromPreferences()
    {
        _syncing = true;
        SelectComboItem(ModeCombo, _preferences.ClickMode);
        SelectComboItem(MouseButtonCombo, _preferences.MouseButton);
        SelectComboItem(ClickTypeCombo, _preferences.ClickType);
        KeyCombo.SelectedValue = _preferences.KeyboardKey;
        IntervalTextBox.Text = _preferences.IntervalMs.ToString();
        SelectComboItem(ThemeCombo, _preferences.ThemeMode);
        SelectComboItem(FontFamilyCombo, _preferences.FontFamily);
        SelectComboItem(FontSizeCombo, _preferences.FontSize);
        MotionToggle.IsChecked = _preferences.MotionEnabled;
        _motionToggleValue = _preferences.MotionEnabled;
        _syncing = false;
        RefreshBindingDisplays();
        ApplyPreferencesToUi();
    }

    public void ApplyPreferencesToUi()
    {
        RefreshPaletteSwatches();
        if (!_preserveMotionToggleTransition) MotionBehavior.RefreshToggle(MotionToggle);
    }

    private void SettingsWindow_SourceInitialized(object? sender, EventArgs e)
    {
        var handle = new WindowInteropHelper(this).Handle;
        NativeMethods.ApplyWindowTheme(handle, ThemeResources.IsDarkMode(_preferences));
    }

    private void SettingsWindow_Closing(object? sender, System.ComponentModel.CancelEventArgs e)
    {
        if (_captureAction is not null) FinishCapture(changed: false);
    }

    private void ClickingNavButton_Click(object sender, RoutedEventArgs e) => SelectPage("Clicking");
    private void KeybindingsNavButton_Click(object sender, RoutedEventArgs e) => SelectPage("Keybindings");
    private void AppearanceNavButton_Click(object sender, RoutedEventArgs e) => SelectPage("Appearance");
    private void AboutNavButton_Click(object sender, RoutedEventArgs e) => SelectPage("About");

    private void SelectPage(string page)
    {
        var targetPage = page switch
        {
            "Keybindings" => KeybindingsPage,
            "Appearance" => AppearancePage,
            "About" => AboutPage,
            _ => ClickingPage
        };
        if (_currentPage is null)
            targetPage.Visibility = Visibility.Visible;
        else
            MotionBehavior.TransitionPage(_currentPage, targetPage);
        _currentPage = targetPage;

        PageTitle.Text = page switch
        {
            "Keybindings" => "Keybindings",
            "Appearance" => "Theme & Appearance",
            "About" => "About",
            _ => "Clicking"
        };
        PageSubtitle.Text = page switch
        {
            "Keybindings" => "Manage global shortcuts for app actions.",
            "Appearance" => "Tune the app surfaces, accent and typography.",
            "About" => "Application details and licensing information.",
            _ => "Choose the input mode and repeat behavior."
        };

        ClickingNavButton.Tag = page == "Clicking" ? "Selected" : null;
        KeybindingsNavButton.Tag = page == "Keybindings" ? "Selected" : null;
        AppearanceNavButton.Tag = page == "Appearance" ? "Selected" : null;
        AboutNavButton.Tag = page == "About" ? "Selected" : null;
    }

    private void ClickPreferences_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_syncing) return;
        _preferences.ClickMode = GetComboText(ModeCombo, "Mouse");
        _preferences.MouseButton = GetComboText(MouseButtonCombo, "Left");
        _preferences.ClickType = GetComboText(ClickTypeCombo, "Single");
        if (KeyCombo.SelectedValue is int key) _preferences.KeyboardKey = key;
        UpdateIntervalFromInput();
        _preferencesChanged(false);
    }

    private void IntervalTextBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        if (_syncing || !IsLoaded) return;
        if (UpdateIntervalFromInput()) _preferencesChanged(false);
    }

    private void IntervalTextBox_LostKeyboardFocus(object sender, KeyboardFocusChangedEventArgs e)
    {
        if (!TryParseInterval(out var interval))
        {
            _syncing = true;
            IntervalTextBox.Text = _preferences.IntervalMs.ToString();
            _syncing = false;
            return;
        }
        if (_preferences.IntervalMs != interval)
        {
            _preferences.IntervalMs = interval;
            _preferencesChanged(false);
        }
    }

    private void IntervalTextBox_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Enter) return;
        e.Handled = true;
        Keyboard.ClearFocus();
    }

    private void IntervalUpButton_Click(object sender, RoutedEventArgs e) => AdjustInterval(10);
    private void IntervalDownButton_Click(object sender, RoutedEventArgs e) => AdjustInterval(-10);

    private void AdjustInterval(int amount)
    {
        var current = TryParseInterval(out var value) ? value : _preferences.IntervalMs;
        var next = Math.Clamp((long)current + amount, 1L, 3_600_000L);
        _syncing = true;
        IntervalTextBox.Text = next.ToString();
        _syncing = false;
        if (_preferences.IntervalMs == next) return;
        _preferences.IntervalMs = (int)next;
        _preferencesChanged(false);
    }

    private bool UpdateIntervalFromInput()
    {
        if (!TryParseInterval(out var interval)) return false;
        if (_preferences.IntervalMs == interval) return false;
        _preferences.IntervalMs = interval;
        return true;
    }

    private bool TryParseInterval(out int interval) =>
        int.TryParse(IntervalTextBox.Text, out interval) && interval is >= 1 and <= 3_600_000;

    private void AppearanceCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_syncing) return;
        _preferences.ThemeMode = GetComboText(ThemeCombo, "System");
        _preferences.FontFamily = GetComboText(FontFamilyCombo, "System");
        _preferences.FontSize = GetComboText(FontSizeCombo, "Medium");
        _preferencesChanged(false);
        RefreshPaletteSwatches();
    }

    private void MotionToggle_Changed(object sender, RoutedEventArgs e)
    {
        if (_syncing) return;
        var enabled = MotionToggle.IsChecked == true;
        var wasEnabled = _motionToggleValue;
        _preferences.MotionEnabled = enabled;
        MotionSettings.SetUserEnabled(enabled);
        if (enabled && !wasEnabled)
            MotionBehavior.TransitionToggle(MotionToggle, fromChecked: false);
        else
            MotionBehavior.RefreshToggle(MotionToggle);
        _motionToggleValue = enabled;
        _preserveMotionToggleTransition = enabled && !wasEnabled;
        try
        {
            _preferencesChanged(false);
        }
        finally
        {
            _preserveMotionToggleTransition = false;
        }
    }

    private void PaletteButton_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button button) return;
        var palette = button.Name.Replace("Swatch", string.Empty, StringComparison.Ordinal);
        _preferences.AccentPalette = palette;
        _preferencesChanged(false);
        RefreshPaletteSwatches();
    }

    private void RefreshPaletteSwatches()
    {
        foreach (var button in PaletteButtons)
        {
            var palette = button.Name.Replace("Swatch", string.Empty, StringComparison.Ordinal);
            button.Tag = new SolidColorBrush(ThemeResources.PaletteColor(palette, ThemeResources.IsDarkMode(_preferences)));
            button.BorderBrush = palette == _preferences.AccentPalette
                ? Application.Current.Resources["AccentBrush"] as Brush
                : Brushes.Transparent;
            button.ToolTip = palette;
        }
    }

    private void RecordButton_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button button || button.Tag is not string action) return;
        if (_captureAction is not null) FinishCapture(changed: false);
        _captureAction = action;
        _captureButton = button;
        _captureButton.Content = "Listening…";
        CaptureMessage.Text = "Press a key combination. Esc cancels recording.";
        _captureStarted();
        Activate();
        _captureButton.Focus();
    }

    private void SettingsWindow_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        var key = e.Key == Key.System ? e.SystemKey : e.Key;
        if (_captureAction is null)
        {
            if (key == Key.Escape)
            {
                e.Handled = true;
                Close();
            }
            return;
        }

        e.Handled = true;
        if (key == Key.Escape)
        {
            CaptureMessage.Text = "Shortcut recording cancelled.";
            FinishCapture(changed: false);
            return;
        }

        if (key is Key.LeftCtrl or Key.RightCtrl or Key.LeftShift or Key.RightShift or Key.LeftAlt or Key.RightAlt or Key.LWin or Key.RWin)
        {
            CaptureMessage.Text = "Add a modifier, then press a non-modifier key.";
            return;
        }

        var virtualKey = KeyInterop.VirtualKeyFromKey(key);
        if (virtualKey is <= 0 or > 255)
        {
            CaptureMessage.Text = "That key cannot be used as a shortcut. Try another key.";
            return;
        }

        var modifiers = HotkeyModifiers.None;
        var pressed = Keyboard.Modifiers;
        if (pressed.HasFlag(ModifierKeys.Control)) modifiers |= HotkeyModifiers.Control;
        if (pressed.HasFlag(ModifierKeys.Alt)) modifiers |= HotkeyModifiers.Alt;
        if (pressed.HasFlag(ModifierKeys.Shift)) modifiers |= HotkeyModifiers.Shift;
        if (pressed.HasFlag(ModifierKeys.Windows)) modifiers |= HotkeyModifiers.Windows;

        var binding = new HotkeyBinding(virtualKey, modifiers);
        var conflict = FindBindingConflict(_captureAction, binding);
        if (conflict is not null)
        {
            CaptureMessage.Text = $"Already assigned to {conflict}. Choose a different shortcut.";
            System.Media.SystemSounds.Exclamation.Play();
            return;
        }

        SetBinding(_captureAction, binding);
        CaptureMessage.Text = $"Saved {binding.ToDisplayString()}.";
        FinishCapture(changed: true);
    }

    private string? FindBindingConflict(string action, HotkeyBinding candidate)
    {
        var bindings = new (string Action, string Label, HotkeyBinding Binding)[]
        {
            ("StartPause", "Start / pause", _preferences.StartPauseHotkey),
            ("ResetSettings", "Reset all settings", _preferences.ResetSettingsHotkey),
            ("ToggleSettings", "Open / close Settings", _preferences.ToggleSettingsHotkey)
        };
        return bindings.FirstOrDefault(item => item.Action != action && item.Binding.ConflictsWith(candidate)).Label;
    }

    private void SetBinding(string action, HotkeyBinding binding)
    {
        switch (action)
        {
            case "StartPause": _preferences.StartPauseHotkey = binding; break;
            case "ResetSettings": _preferences.ResetSettingsHotkey = binding; break;
            case "ToggleSettings": _preferences.ToggleSettingsHotkey = binding; break;
        }
    }

    private void FinishCapture(bool changed)
    {
        if (_captureAction is null) return;
        var action = _captureAction;
        _captureAction = null;
        if (_captureButton is not null) _captureButton.Content = "Record";
        _captureButton = null;
        _captureFinished(changed);
        if (!changed) return;
        _preferencesChanged(true);
        RefreshBindingDisplays();
    }

    private void RefreshBindingDisplays()
    {
        StartPauseDisplay.Text = _preferences.StartPauseHotkey.ToDisplayString();
        ResetSettingsDisplay.Text = _preferences.ResetSettingsHotkey.ToDisplayString();
        ToggleSettingsDisplay.Text = _preferences.ToggleSettingsHotkey.ToDisplayString();
    }

    private void RestoreShortcutDefaults_Click(object sender, RoutedEventArgs e)
    {
        var defaults = AppPreferences.CreateDefaults();
        _preferences.StartPauseHotkey = defaults.StartPauseHotkey;
        _preferences.ResetSettingsHotkey = defaults.ResetSettingsHotkey;
        _preferences.ToggleSettingsHotkey = defaults.ToggleSettingsHotkey;
        CaptureMessage.Text = "Default shortcuts restored.";
        _preferencesChanged(true);
        RefreshBindingDisplays();
    }

    private void RestoreAllDefaults_Click(object sender, RoutedEventArgs e)
    {
        if (FluentDialog.Show(this,
                "Restore all clicking, shortcut and appearance preferences to their defaults?",
                "Restore all defaults", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes)
            return;
        _preferences.ResetTo(AppPreferences.CreateDefaults());
        CaptureMessage.Text = "All preferences restored.";
        RefreshFromPreferences();
        _preferencesChanged(true);
    }

    private void CheckForUpdates_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            Process.Start(new ProcessStartInfo("https://github.com/1NotAmon/ameng-auto-clicker/releases/latest")
            {
                UseShellExecute = true
            });
        }
        catch (Exception ex) when (ex is InvalidOperationException or System.ComponentModel.Win32Exception)
        {
            FluentDialog.Show(this, "Could not open the GitHub Releases page in your default browser.", "Unable to open link", MessageBoxButton.OK, MessageBoxImage.Information);
        }
    }

    private void LicenseLink_RequestNavigate(object sender, RequestNavigateEventArgs e)
    {
        try
        {
            Process.Start(new ProcessStartInfo(e.Uri.AbsoluteUri) { UseShellExecute = true });
            e.Handled = true;
        }
        catch (Exception ex) when (ex is InvalidOperationException or System.ComponentModel.Win32Exception)
        {
            FluentDialog.Show(this, "Could not open the link in your default browser.", "Unable to open link", MessageBoxButton.OK, MessageBoxImage.Information);
        }
    }

    private void BackButton_Click(object sender, RoutedEventArgs e) => Close();

    private static string GetComboText(ComboBox combo, string fallback) =>
        (combo.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? fallback;

    private static void SelectComboItem(ComboBox combo, string value)
    {
        combo.SelectedItem = combo.Items.OfType<ComboBoxItem>()
            .FirstOrDefault(item => string.Equals(item.Content?.ToString(), value, StringComparison.Ordinal));
    }
}
