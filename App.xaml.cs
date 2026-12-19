using Microsoft.Win32;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Threading;

namespace AmonClicker;

public partial class App : Application
{
    private AppPreferences _preferences = null!;

    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        ShutdownMode = ShutdownMode.OnExplicitShutdown;

        var startupWindow = new StartupWindow();
        MainWindow = startupWindow;
        startupWindow.Show();
        await LetStartupWindowRenderAsync();

        try
        {
            startupWindow.SetStatus("Loading preferences…", 25);
            await LetStartupWindowRenderAsync();
            _preferences = await Task.Run(PreferencesStore.Load);

            startupWindow.SetStatus("Preparing appearance…", 58);
            await LetStartupWindowRenderAsync();
            ThemeResources.Apply(this, _preferences);
            MotionSettings.SetUserEnabled(_preferences.MotionEnabled);
            MotionSettings.RefreshSystemPolicy();
            SystemEvents.UserPreferenceChanged += OnUserPreferenceChanged;

            startupWindow.SetStatus("Opening main window…", 82);
            await LetStartupWindowRenderAsync();
            var window = new MainWindow(_preferences);
            MainWindow = window;
            ShutdownMode = ShutdownMode.OnMainWindowClose;
            window.Show();
            await LetStartupWindowRenderAsync();
            startupWindow.Close();
        }
        catch (Exception ex)
        {
            SystemEvents.UserPreferenceChanged -= OnUserPreferenceChanged;
            startupWindow.Close();
            MessageBox.Show(
                $"Ameng Auto Clicker could not finish starting.\n\n{ex.Message}",
                "Startup error",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
            Shutdown(-1);
        }
    }

    protected override void OnExit(ExitEventArgs e)
    {
        SystemEvents.UserPreferenceChanged -= OnUserPreferenceChanged;
        base.OnExit(e);
    }

    private static async Task LetStartupWindowRenderAsync()
    {
        await Current.Dispatcher.InvokeAsync(static () => { }, DispatcherPriority.ContextIdle);
    }

    private void OnUserPreferenceChanged(object? sender, UserPreferenceChangedEventArgs e)
    {
        MotionSettings.RefreshSystemPolicy();
        if (_preferences.ThemeMode != "System") return;
        Dispatcher.BeginInvoke(new Action(() =>
        {
            ThemeResources.Apply(this, _preferences);
            foreach (Window window in Current.Windows)
            {
                var handle = new WindowInteropHelper(window).Handle;
                if (handle != IntPtr.Zero)
                    NativeMethods.ApplyWindowTheme(handle, ThemeResources.IsDarkMode(_preferences));
                if (window is SettingsWindow settings) settings.ApplyPreferencesToUi();
            }
        }));
    }
}
