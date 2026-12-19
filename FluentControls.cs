using Microsoft.Win32;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Media;

namespace AmonClicker;

internal static class ThemeResources
{
    private static readonly IReadOnlyDictionary<string, Color> LightPalettes = new Dictionary<string, Color>
    {
        ["Blue"] = Color.FromRgb(0, 103, 192),
        ["Violet"] = Color.FromRgb(116, 81, 166),
        ["Teal"] = Color.FromRgb(0, 120, 120),
        ["Green"] = Color.FromRgb(16, 124, 65),
        ["Rose"] = Color.FromRgb(196, 60, 87)
    };

    private static readonly IReadOnlyDictionary<string, Color> DarkPalettes = new Dictionary<string, Color>
    {
        ["Blue"] = Color.FromRgb(96, 205, 255),
        ["Violet"] = Color.FromRgb(190, 164, 232),
        ["Teal"] = Color.FromRgb(112, 213, 210),
        ["Green"] = Color.FromRgb(108, 203, 95),
        ["Rose"] = Color.FromRgb(255, 153, 172)
    };

    public static void Apply(Application application, AppPreferences preferences)
    {
        var dark = IsDarkMode(preferences);
        var accent = (dark ? DarkPalettes : LightPalettes).GetValueOrDefault(preferences.AccentPalette, LightPalettes["Blue"]);
        var accentHover = preferences.AccentPalette == "Blue"
            ? (dark ? Color.FromRgb(128, 216, 255) : Color.FromRgb(25, 117, 201))
            : Shift(accent, dark ? 1.08 : 1.08);
        var accentPressed = preferences.AccentPalette == "Blue"
            ? (dark ? Color.FromRgb(64, 184, 234) : Color.FromRgb(0, 90, 158))
            : Shift(accent, 0.90);

        SetBrush(application, "WindowBackgroundBrush", dark ? Color.FromRgb(32, 32, 32) : Color.FromRgb(243, 243, 243));
        SetBrush(application, "SurfaceBrush", dark ? Color.FromRgb(43, 43, 43) : Colors.White);
        SetBrush(application, "SurfaceSecondaryBrush", dark ? Color.FromRgb(50, 50, 50) : Color.FromRgb(249, 249, 249));
        SetBrush(application, "SurfaceTertiaryBrush", dark ? Color.FromRgb(56, 56, 56) : Color.FromRgb(240, 240, 240));
        SetBrush(application, "TextPrimaryBrush", dark ? Colors.White : Color.FromRgb(26, 26, 26));
        SetBrush(application, "TextSecondaryBrush", dark ? Color.FromRgb(189, 189, 189) : Color.FromRgb(96, 96, 96));
        SetBrush(application, "TextDisabledBrush", dark ? Color.FromRgb(112, 112, 112) : Color.FromRgb(160, 160, 160));
        SetBrush(application, "BorderBrush", dark ? Color.FromRgb(64, 64, 64) : Color.FromRgb(229, 229, 229));
        SetBrush(application, "DividerBrush", dark ? Color.FromRgb(61, 61, 61) : Color.FromRgb(230, 230, 230));
        SetBrush(application, "AccentBrush", accent);
        SetBrush(application, "AccentHoverBrush", accentHover);
        SetBrush(application, "AccentPressedBrush", accentPressed);
        SetBrush(application, "AccentTextBrush", dark ? Color.FromRgb(32, 32, 32) : Colors.White);
        SetBrush(application, "SuccessBrush", dark ? Color.FromRgb(108, 203, 95) : Color.FromRgb(16, 124, 16));
        SetBrush(application, "DangerBrush", dark ? Color.FromRgb(255, 153, 172) : Color.FromRgb(196, 60, 87));

        application.Resources["AppFontFamily"] = new FontFamily(FontName(preferences.FontFamily));
        var scale = preferences.FontSize switch { "Small" => 0.92, "Large" => 1.14, _ => 1.0 };
        application.Resources["PageTitleFontSize"] = 28.0 * scale;
        application.Resources["SectionTitleFontSize"] = 20.0 * scale;
        application.Resources["CardTitleFontSize"] = 16.0 * scale;
        application.Resources["BodyFontSize"] = 14.0 * scale;
        application.Resources["SecondaryFontSize"] = 12.0 * scale;
        application.Resources["CaptionFontSize"] = 11.0 * scale;
        application.Resources["ButtonFontSize"] = 14.0 * scale;
        application.Resources["IntervalFontSize"] = 64.0 * scale;
        application.Resources["PreviewFontSize"] = 24.0 * scale;
    }

    public static bool IsDarkMode(AppPreferences preferences) => preferences.ThemeMode switch
    {
        "Dark" => true,
        "Light" => false,
        _ => IsSystemDark()
    };

    public static Color PaletteColor(string name, bool dark) =>
        (dark ? DarkPalettes : LightPalettes).GetValueOrDefault(name, LightPalettes["Blue"]);

    private static string FontName(string family) => family switch
    {
        "Sans-serif" => "Segoe UI",
        "Monospace" => "Consolas",
        "Serif" => "Georgia",
        _ => "Segoe UI Variable"
    };

    private static void SetBrush(Application application, string key, Color color)
    {
        var brush = new SolidColorBrush(color);
        brush.Freeze();
        application.Resources[key] = brush;
    }

    private static Color Shift(Color color, double factor) => Color.FromRgb(
        (byte)Math.Clamp(color.R * factor, 0, 255),
        (byte)Math.Clamp(color.G * factor, 0, 255),
        (byte)Math.Clamp(color.B * factor, 0, 255));

    private static bool IsSystemDark()
    {
        try
        {
            var value = Registry.GetValue(
                @"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize",
                "AppsUseLightTheme", 1);
            return value is int mode && mode == 0;
        }
        catch
        {
            return false;
        }
    }
}

internal static class NativeMethods
{
    public const int WmHotkey = 0x0312;
    public const uint ModNoRepeat = 0x4000;
    public const uint DwmwaUseImmersiveDarkMode = 20;
    public const uint DwmwaWindowCornerPreference = 33;
    public const int DwmWindowCornerRound = 2;

    private const uint InputMouse = 0;
    private const uint InputKeyboard = 1;
    private const uint MouseLeftDown = 0x0002;
    private const uint MouseLeftUp = 0x0004;
    private const uint MouseRightDown = 0x0008;
    private const uint MouseRightUp = 0x0010;
    private const uint KeyEventExtended = 0x0001;
    private const uint KeyEventKeyUp = 0x0002;

    public static bool SendMouseClick(bool rightButton, bool doubleClick)
    {
        var down = rightButton ? MouseRightDown : MouseLeftDown;
        var up = rightButton ? MouseRightUp : MouseLeftUp;
        var inputs = doubleClick
            ? new[] { MouseInput(down), MouseInput(up), MouseInput(down), MouseInput(up) }
            : new[] { MouseInput(down), MouseInput(up) };
        return SendInput((uint)inputs.Length, inputs, Marshal.SizeOf<Input>()) == (uint)inputs.Length;
    }

    public static bool SendKeyPress(int virtualKey)
    {
        var extended = IsExtendedKey(virtualKey) ? KeyEventExtended : 0u;
        var inputs = new[]
        {
            KeyboardInput((ushort)virtualKey, extended),
            KeyboardInput((ushort)virtualKey, extended | KeyEventKeyUp)
        };
        return SendInput((uint)inputs.Length, inputs, Marshal.SizeOf<Input>()) == (uint)inputs.Length;
    }

    public static bool RegisterHotKey(IntPtr window, int id, uint modifiers, uint key) =>
        RegisterHotKeyNative(window, id, modifiers, key);

    public static bool UnregisterHotKey(IntPtr window, int id) => UnregisterHotKeyNative(window, id);

    public static void ApplyWindowTheme(IntPtr window, bool dark)
    {
        var darkValue = dark ? 1 : 0;
        var corner = DwmWindowCornerRound;
        _ = DwmSetWindowAttribute(window, DwmwaUseImmersiveDarkMode, ref darkValue, sizeof(int));
        _ = DwmSetWindowAttribute(window, DwmwaWindowCornerPreference, ref corner, sizeof(int));
    }

    private static bool IsExtendedKey(int key) => key is 0x2D or 0x2E or 0x24 or 0x23 or 0x21 or 0x22 or 0x25 or 0x27 or 0x26 or 0x28 or 0xA3 or 0xA5 or 0x90 or 0x6F;

    private static Input MouseInput(uint flags) => new()
    {
        Type = InputMouse,
        Data = new InputUnion { Mouse = new MouseInputData { Flags = flags } }
    };

    private static Input KeyboardInput(ushort virtualKey, uint flags) => new()
    {
        Type = InputKeyboard,
        Data = new InputUnion { Keyboard = new KeyboardInputData { VirtualKey = virtualKey, Flags = flags } }
    };

    [DllImport("user32.dll", SetLastError = true)]
    private static extern uint SendInput(uint inputCount, [In] Input[] inputs, int inputSize);

    [DllImport("user32.dll", EntryPoint = "RegisterHotKey", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool RegisterHotKeyNative(IntPtr windowHandle, int id, uint modifiers, uint virtualKey);

    [DllImport("user32.dll", EntryPoint = "UnregisterHotKey", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool UnregisterHotKeyNative(IntPtr windowHandle, int id);

    [DllImport("dwmapi.dll", PreserveSig = true)]
    private static extern int DwmSetWindowAttribute(IntPtr window, uint attribute, ref int value, int valueSize);

    [StructLayout(LayoutKind.Explicit, Size = 40)]
    private struct Input
    {
        [FieldOffset(0)] public uint Type;
        [FieldOffset(8)] public InputUnion Data;
    }

    [StructLayout(LayoutKind.Explicit, Size = 32)]
    private struct InputUnion
    {
        [FieldOffset(0)] public MouseInputData Mouse;
        [FieldOffset(0)] public KeyboardInputData Keyboard;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct MouseInputData
    {
        public int Dx;
        public int Dy;
        public uint MouseData;
        public uint Flags;
        public uint Time;
        public UIntPtr ExtraInfo;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct KeyboardInputData
    {
        public ushort VirtualKey;
        public ushort ScanCode;
        public uint Flags;
        public uint Time;
        public UIntPtr ExtraInfo;
    }
}
