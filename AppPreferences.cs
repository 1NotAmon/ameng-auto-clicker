using System.Text.Json;

namespace AmonClicker;

internal sealed class AppPreferences
{
    public int IntervalMs { get; set; } = 100;
    public string ClickMode { get; set; } = "Mouse";
    public string MouseButton { get; set; } = "Left";
    public string ClickType { get; set; } = "Single";
    public int KeyboardKey { get; set; } = 32;
    public string ThemeMode { get; set; } = "System";
    public string AccentPalette { get; set; } = "Blue";
    public string FontFamily { get; set; } = "System";
    public string FontSize { get; set; } = "Medium";
    public bool MotionEnabled { get; set; } = true;
    public HotkeyBinding StartPauseHotkey { get; set; } = new(117);
    public HotkeyBinding ResetSettingsHotkey { get; set; } = new(82, HotkeyModifiers.Control | HotkeyModifiers.Alt);
    public HotkeyBinding ToggleSettingsHotkey { get; set; } = new(83, HotkeyModifiers.Control | HotkeyModifiers.Alt);

    public static AppPreferences CreateDefaults() => new();

    public void ResetTo(AppPreferences defaults)
    {
        IntervalMs = defaults.IntervalMs;
        ClickMode = defaults.ClickMode;
        MouseButton = defaults.MouseButton;
        ClickType = defaults.ClickType;
        KeyboardKey = defaults.KeyboardKey;
        ThemeMode = defaults.ThemeMode;
        AccentPalette = defaults.AccentPalette;
        FontFamily = defaults.FontFamily;
        FontSize = defaults.FontSize;
        MotionEnabled = defaults.MotionEnabled;
        StartPauseHotkey = defaults.StartPauseHotkey.Clone();
        ResetSettingsHotkey = defaults.ResetSettingsHotkey.Clone();
        ToggleSettingsHotkey = defaults.ToggleSettingsHotkey.Clone();
    }

    public void Normalize()
    {
        if (IntervalMs is < 1 or > 3_600_000) IntervalMs = 100;
        if (ClickMode is not ("Mouse" or "Keyboard")) ClickMode = "Mouse";
        if (MouseButton is not ("Left" or "Right")) MouseButton = "Left";
        if (ClickType is not ("Single" or "Double")) ClickType = "Single";
        if (!KeyCatalog.IsClickableKey(KeyboardKey)) KeyboardKey = 32;
        if (ThemeMode is not ("System" or "Light" or "Dark")) ThemeMode = "System";
        if (AccentPalette is not ("Blue" or "Violet" or "Teal" or "Green" or "Rose")) AccentPalette = "Blue";
        if (FontFamily is not ("System" or "Sans-serif" or "Monospace" or "Serif")) FontFamily = "System";
        if (FontSize is not ("Small" or "Medium" or "Large")) FontSize = "Medium";
        StartPauseHotkey ??= new HotkeyBinding(117);
        ResetSettingsHotkey ??= new HotkeyBinding(82, HotkeyModifiers.Control | HotkeyModifiers.Alt);
        ToggleSettingsHotkey ??= new HotkeyBinding(83, HotkeyModifiers.Control | HotkeyModifiers.Alt);
        StartPauseHotkey.Normalize();
        ResetSettingsHotkey.Normalize();
        ToggleSettingsHotkey.Normalize();
    }
}

internal sealed record KeyChoice(int VirtualKey, string Label)
{
    public override string ToString() => Label;
}

internal static class KeyCatalog
{
    public static IReadOnlyList<KeyChoice> ClickKeys { get; } = BuildClickKeys();

    public static bool IsClickableKey(int virtualKey) => ClickKeys.Any(key => key.VirtualKey == virtualKey);

    public static string Name(int virtualKey) => virtualKey switch
    {
        >= 65 and <= 90 => ((char)virtualKey).ToString(),
        >= 48 and <= 57 => ((char)virtualKey).ToString(),
        >= 112 and <= 135 => $"F{virtualKey - 111}",
        32 => "Space",
        13 => "Enter",
        9 => "Tab",
        27 => "Esc",
        8 => "Backspace",
        46 => "Delete",
        45 => "Insert",
        36 => "Home",
        35 => "End",
        33 => "Page Up",
        34 => "Page Down",
        38 => "Up",
        40 => "Down",
        37 => "Left",
        39 => "Right",
        44 => "Print Screen",
        188 => ",",
        190 => ".",
        189 => "-",
        187 => "+",
        191 => "/",
        186 => ";",
        222 => "'",
        219 => "[",
        221 => "]",
        220 => "\\",
        192 => "`",
        _ => $"VK {virtualKey:X2}"
    };

    private static IReadOnlyList<KeyChoice> BuildClickKeys()
    {
        var keys = new List<KeyChoice>();
        for (var key = 65; key <= 90; key++) keys.Add(new KeyChoice(key, Name(key)));
        for (var key = 48; key <= 57; key++) keys.Add(new KeyChoice(key, Name(key)));
        for (var key = 112; key <= 135; key++) keys.Add(new KeyChoice(key, Name(key)));
        foreach (var key in new[] { 32, 13, 9, 27, 8, 46, 45, 36, 35, 33, 34, 38, 40, 37, 39, 44 })
            keys.Add(new KeyChoice(key, Name(key)));
        return keys;
    }
}

[Flags]
internal enum HotkeyModifiers : uint
{
    None = 0,
    Alt = 1,
    Control = 2,
    Shift = 4,
    Windows = 8
}

internal sealed class HotkeyBinding
{
    public int Key { get; set; }
    public HotkeyModifiers Modifiers { get; set; }

    public HotkeyBinding() : this(117) { }

    public HotkeyBinding(int key, HotkeyModifiers modifiers = HotkeyModifiers.None)
    {
        Key = key;
        Modifiers = modifiers;
    }

    public HotkeyBinding Clone() => new(Key, Modifiers);

    public bool ConflictsWith(HotkeyBinding other) => Key == other.Key && Modifiers == other.Modifiers;

    public void Normalize()
    {
        if (Key is <= 0 or > 255) Key = 117;
        Modifiers &= HotkeyModifiers.Alt | HotkeyModifiers.Control | HotkeyModifiers.Shift | HotkeyModifiers.Windows;
    }

    public string ToDisplayString()
    {
        var parts = new List<string>();
        if (Modifiers.HasFlag(HotkeyModifiers.Control)) parts.Add("Ctrl");
        if (Modifiers.HasFlag(HotkeyModifiers.Alt)) parts.Add("Alt");
        if (Modifiers.HasFlag(HotkeyModifiers.Shift)) parts.Add("Shift");
        if (Modifiers.HasFlag(HotkeyModifiers.Windows)) parts.Add("Win");
        parts.Add(KeyCatalog.Name(Key));
        return string.Join(" + ", parts);
    }
}

internal static class PreferencesStore
{
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    public static string SettingsPath
    {
        get
        {
            var local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            if (string.IsNullOrWhiteSpace(local)) local = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
            return Path.Combine(local, "AmonClicker", "settings.json");
        }
    }

    public static AppPreferences Load()
    {
        try
        {
            if (File.Exists(SettingsPath))
            {
                var loaded = JsonSerializer.Deserialize<AppPreferences>(File.ReadAllText(SettingsPath), JsonOptions);
                if (loaded is not null)
                {
                    loaded.Normalize();
                    return loaded;
                }
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
        {
            // Corrupt or unavailable settings fall back to safe defaults.
        }
        return AppPreferences.CreateDefaults();
    }

    public static void Save(AppPreferences preferences)
    {
        var path = SettingsPath;
        var directory = Path.GetDirectoryName(path)!;
        Directory.CreateDirectory(directory);
        var temp = path + ".tmp";
        File.WriteAllText(temp, JsonSerializer.Serialize(preferences, JsonOptions));
        File.Move(temp, path, overwrite: true);
    }
}
