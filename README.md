# 阿孟萬能連點器 3.0 | Ameng Auto Clicker

Ameng Auto Clicker is a Windows desktop auto-clicker built with C# and .NET 8 WPF. The app UI is in English. This release replaces the repository's former Python application with the WPF application while preserving the existing input features and settings data.

阿孟萬能連點器 3.0 是以 C#、.NET 8 與 WPF 製作的 Windows 桌面連點工具，程式介面維持英文。本版以 WPF 程式取代儲存庫原有的 Python 應用程式；既有滑鼠／鍵盤操作與本機設定資料格式予以保留。

## Download

Download the latest self-contained Windows x64 executable from [GitHub Releases](https://github.com/1NotAmon/ameng-auto-clicker/releases/latest). The About page's **Check for updates** button opens the same Releases page. The executable does not require a separately installed .NET runtime.

## Features

- Repeats left- or right-button mouse clicks in single- or double-click mode.
- Repeats a selected keyboard key, including letters, digits, function keys, and common navigation keys.
- Configures a repeat interval from 1 to 3,600,000 milliseconds.
- Keeps the main view focused on status, repeat interval, **Start / Pause**, and **Settings**.
- Includes Clicking, Keybindings, Theme & Appearance, and About pages.
- Records global shortcuts for Start/Pause, reset, and opening or closing Settings; conflicting bindings are rejected with a message.
- Supports Light, Dark, and System themes; five accent palettes; four font families; and three text sizes.
- Applies and persists preferences immediately.
- Uses `SendInput`, `RegisterHotKey`, Windows virtual-key codes, DWM window-theme integration, and a centralized WPF Fluent motion system.
- Respects the Windows client-area animation setting and offers an in-app motion toggle.

Default shortcuts are `F6` for Start/Pause, `Ctrl + Alt + R` to restore preferences, and `Ctrl + Alt + S` to open or close Settings.

## Build from source

Use Windows with the .NET 8 SDK. From the repository root:

```powershell
dotnet restore .\AmengAutoClicker.csproj
dotnet run --project .\AmengAutoClicker.csproj
dotnet build .\AmengAutoClicker.csproj -c Release
```

Publish a compressed, self-contained, single-file Windows x64 build:

```powershell
dotnet publish .\AmengAutoClicker.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true -o .\publish
```

The resulting executable is `publish\AmengAutoClicker.exe`. The GitHub Actions workflow builds the project on Windows and produces a release artifact for version tags.

## Settings compatibility

Settings remain at `%LOCALAPPDATA%\AmonClicker\settings.json` intentionally, so existing installations keep their preferences without migration. The preference fields and virtual-key values are unchanged.

## Startup performance

A previous validation build on this workstation took about 24 seconds from launch until the main window appeared. Those measurements were not a controlled benchmark, and the startup status window appears after most .NET/WPF startup work. Renaming the app does not fix or establish an improvement in cold-start time; no performance fix is claimed in this release.

## License and usage

The application is distributed under the MIT License; see [LICENSE](LICENSE). Windows scheduling and the target application affect the actual repeat rate, so a 1 ms interval does not guarantee an exact 1 ms cadence. Windows also restricts lower-privilege applications from sending input to elevated applications. Follow the target application's rules; this tool does not bypass anti-cheat or other security controls.
