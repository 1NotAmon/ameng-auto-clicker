using Microsoft.Win32;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;

namespace AmonClicker;

public partial class MainWindow : Window
{
    private const int StartPauseHotkeyId = 0xA671;
    private const int ResetHotkeyId = 0xA672;
    private const int SettingsHotkeyId = 0xA673;

    private readonly AppPreferences _preferences;
    private readonly HashSet<int> _registeredHotkeys = [];
    private SettingsWindow? _settingsWindow;
    private CancellationTokenSource? _clickCancellation;
    private HwndSource? _windowSource;
    private bool _isRunning;
    private bool _hasStarted;
    private bool _capturingHotkey;
    private bool _closing;

    internal MainWindow(AppPreferences preferences)
    {
        InitializeComponent();
        _preferences = preferences;
        MotionSettings.SetUserEnabled(preferences.MotionEnabled);
        MotionWindow.Attach(this);
        Loaded += MainWindow_Loaded;
        SourceInitialized += MainWindow_SourceInitialized;
        Closed += MainWindow_Closed;
        RefreshFromPreferences();
    }

    private void MainWindow_Loaded(object sender, RoutedEventArgs e)
    {
        ApplyNativeWindowTheme();
        RegisterAllHotkeys(showErrors: false);
    }

    private void MainWindow_SourceInitialized(object? sender, EventArgs e)
    {
        var handle = new WindowInteropHelper(this).Handle;
        _windowSource = HwndSource.FromHwnd(handle);
        _windowSource?.AddHook(WindowMessageHook);
        ApplyNativeWindowTheme();
        RegisterAllHotkeys(showErrors: false);
    }

    private IntPtr WindowMessageHook(IntPtr hwnd, int message, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (message == MotionSettings.WmSettingChange)
        {
            MotionSettings.RefreshSystemPolicy();
            return IntPtr.Zero;
        }
        if (message != NativeMethods.WmHotkey) return IntPtr.Zero;
        switch (wParam.ToInt32())
        {
            case StartPauseHotkeyId:
                ToggleClicking();
                handled = true;
                break;
            case ResetHotkeyId:
                ResetAllPreferences(confirm: true);
                handled = true;
                break;
            case SettingsHotkeyId:
                ToggleSettings();
                handled = true;
                break;
        }
        return IntPtr.Zero;
    }

    private void MainWindow_Closed(object? sender, EventArgs e)
    {
        _closing = true;
        UnregisterAllHotkeys();
        _windowSource?.RemoveHook(WindowMessageHook);
        _clickCancellation?.Cancel();
        _clickCancellation?.Dispose();
        _settingsWindow?.Close();
    }

    private void StartPauseButton_Click(object sender, RoutedEventArgs e) => ToggleClicking();

    private void SettingsButton_Click(object sender, RoutedEventArgs e) => ToggleSettings();

    private void ToggleClicking()
    {
        if (_isRunning) PauseClicking();
        else StartClicking();
    }

    private void StartClicking()
    {
        var selectedKey = _preferences.KeyboardKey;
        if (_preferences.ClickMode == "Keyboard" &&
            _preferences.StartPauseHotkey.Modifiers == HotkeyModifiers.None &&
            _preferences.StartPauseHotkey.Key == selectedKey)
        {
            FluentDialog.Show(this,
                "The repeated key conflicts with the Start / Pause shortcut. Change one of these keys in Settings.",
                "Key conflict", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        _clickCancellation?.Dispose();
        _clickCancellation = new CancellationTokenSource();
        var token = _clickCancellation.Token;
        var interval = TimeSpan.FromMilliseconds(_preferences.IntervalMs);
        var keyboardMode = _preferences.ClickMode == "Keyboard";
        var rightButton = _preferences.MouseButton == "Right";
        var doubleClick = _preferences.ClickType == "Double";
        _isRunning = true;
        _hasStarted = true;
        UpdateMainView();

        _ = Task.Run(async () =>
        {
            try
            {
                while (!token.IsCancellationRequested)
                {
                    var success = keyboardMode
                        ? NativeMethods.SendKeyPress(selectedKey)
                        : NativeMethods.SendMouseClick(rightButton, doubleClick);
                    if (!success)
                    {
                        await Dispatcher.InvokeAsync(() =>
                        {
                            if (_closing) return;
                            PauseClicking();
                            FluentDialog.Show(this,
                                "Windows could not send the input event. If the target app runs as administrator, run Ameng Auto Clicker at the same privilege level.",
                                "Input failed", MessageBoxButton.OK, MessageBoxImage.Warning);
                        });
                        return;
                    }
                    await Task.Delay(interval, token).ConfigureAwait(false);
                }
            }
            catch (OperationCanceledException)
            {
                // Normal pause.
            }
        }, token);
    }

    private void PauseClicking()
    {
        var source = _clickCancellation;
        _clickCancellation = null;
        _isRunning = false;
        source?.Cancel();
        source?.Dispose();
        UpdateMainView();
    }

    private void ToggleSettings()
    {
        if (_settingsWindow is { IsVisible: true })
        {
            _settingsWindow.Close();
            return;
        }

        _settingsWindow = new SettingsWindow(
            _preferences,
            OnPreferencesChanged,
            BeginHotkeyCapture,
            EndHotkeyCapture)
        {
            Owner = this
        };
        _settingsWindow.Closed += (_, _) =>
        {
            _settingsWindow = null;
            RegisterAllHotkeys(showErrors: false);
        };
        _settingsWindow.Show();
    }

    private void BeginHotkeyCapture()
    {
        _capturingHotkey = true;
        UnregisterAllHotkeys();
    }

    private void EndHotkeyCapture(bool changed)
    {
        _capturingHotkey = false;
        if (!changed) RegisterAllHotkeys(showErrors: false);
    }

    private void ResetAllPreferences(bool confirm)
    {
        if (confirm && FluentDialog.Show(this,
                "Restore all preferences to their defaults?",
                "Reset preferences", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes)
            return;

        PauseClicking();
        _hasStarted = false;
        _preferences.ResetTo(AppPreferences.CreateDefaults());
        OnPreferencesChanged(hotkeysChanged: true);
        _settingsWindow?.RefreshFromPreferences();
    }

    private void OnPreferencesChanged(bool hotkeysChanged)
    {
        try
        {
            PreferencesStore.Save(_preferences);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            FluentDialog.Show(this,
                "Your change is active, but it could not be saved to the local settings file.",
                "Could not save settings", MessageBoxButton.OK, MessageBoxImage.Warning);
        }

        MotionSettings.SetUserEnabled(_preferences.MotionEnabled);
        ThemeResources.Apply(Application.Current, _preferences);
        ApplyNativeThemeToAllWindows();
        RefreshFromPreferences();
        _settingsWindow?.ApplyPreferencesToUi();
        if (hotkeysChanged) RegisterAllHotkeys(showErrors: true);
    }

    private void RefreshFromPreferences()
    {
        IntervalLabel.Text = _preferences.IntervalMs.ToString("N0");
        ModeSummary.Text = _preferences.ClickMode;
        ActionSummary.Text = _preferences.ClickMode == "Keyboard"
            ? KeyCatalog.Name(_preferences.KeyboardKey)
            : $"{_preferences.MouseButton} button · {_preferences.ClickType} click";
        ThemeSummary.Text = $"{_preferences.ThemeMode} · {_preferences.AccentPalette}";
        HotkeyHint.Text = $"{_preferences.StartPauseHotkey.ToDisplayString()} to start or pause";
        UpdateMainView();
    }

    private void UpdateMainView()
    {
        StartPauseText.Text = _isRunning ? "Pause" : "Start";
        StartPauseGlyph.Text = _isRunning ? "\uE769" : "\uE768";
        var label = _isRunning ? "Running" : (_hasStarted ? "Paused" : "Ready");
        var description = _isRunning
            ? "Sending input at your selected interval."
            : (_hasStarted ? "Automation is paused." : "Your automation is ready when you are.");
        var indicatorBrush = _isRunning
            ? Application.Current.Resources["SuccessBrush"] as Brush
            : Application.Current.Resources["TextSecondaryBrush"] as Brush;
        MotionBehavior.TransitionStatus(StatusLabel, StatusDescription, StatusIndicator, label, description, indicatorBrush ?? Brushes.Transparent);
    }

    private void RegisterAllHotkeys(bool showErrors)
    {
        UnregisterAllHotkeys();
        if (_capturingHotkey || !IsLoaded || !IsVisible) return;

        var handle = new WindowInteropHelper(this).Handle;
        if (handle == IntPtr.Zero) return;
        var bindings = new (int Id, string Name, HotkeyBinding Binding)[]
        {
            (StartPauseHotkeyId, "Start / pause", _preferences.StartPauseHotkey),
            (ResetHotkeyId, "Reset preferences", _preferences.ResetSettingsHotkey),
            (SettingsHotkeyId, "Open / close Settings", _preferences.ToggleSettingsHotkey)
        };
        var failed = new List<string>();
        var registered = new List<HotkeyBinding>();
        foreach (var entry in bindings)
        {
            if (registered.Any(binding => binding.ConflictsWith(entry.Binding)))
            {
                failed.Add(entry.Name);
                continue;
            }
            var modifiers = (uint)entry.Binding.Modifiers | NativeMethods.ModNoRepeat;
            if (NativeMethods.RegisterHotKey(handle, entry.Id, modifiers, (uint)entry.Binding.Key))
            {
                _registeredHotkeys.Add(entry.Id);
                registered.Add(entry.Binding);
            }
            else
            {
                failed.Add($"{entry.Name} ({entry.Binding.ToDisplayString()})");
            }
        }

        if (showErrors && failed.Count > 0)
        {
            FluentDialog.Show(this,
                "These shortcuts could not be registered because they conflict or are already used by another app:\n\n" + string.Join("\n", failed),
                "Shortcut conflict", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private void UnregisterAllHotkeys()
    {
        var handle = new WindowInteropHelper(this).Handle;
        if (handle == IntPtr.Zero) return;
        foreach (var id in _registeredHotkeys) NativeMethods.UnregisterHotKey(handle, id);
        _registeredHotkeys.Clear();
    }

    private void ApplyNativeWindowTheme()
    {
        if (_windowSource is null) return;
        var handle = new WindowInteropHelper(this).Handle;
        NativeMethods.ApplyWindowTheme(handle, ThemeResources.IsDarkMode(_preferences));
    }

    private void ApplyNativeThemeToAllWindows()
    {
        foreach (Window window in Application.Current.Windows)
        {
            if (!new WindowInteropHelper(window).Handle.Equals(IntPtr.Zero))
                NativeMethods.ApplyWindowTheme(new WindowInteropHelper(window).Handle, ThemeResources.IsDarkMode(_preferences));
        }
    }
}
