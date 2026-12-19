# Changelog

## 3.0.0

- Replaced the repository's former Python/customtkinter application on `main` with the C# / .NET 8 WPF application. The historical `v2.0.0` release is retained on GitHub.
- Renamed the product to **阿孟萬能連點器 3.0 / Ameng Auto Clicker**, updated the assembly, executable, icon, logo resources, About version, and application-facing text.
- Preserved mouse and keyboard input behavior, global shortcuts, existing preference fields, virtual-key values, and `%LOCALAPPDATA%\AmonClicker\settings.json` for settings compatibility.
- Connected **Check for updates** to the GitHub Releases page.
- Added a Windows .NET 8 build workflow for the source and self-contained x64 release artifact.
- Kept the MIT license. No claim is made that the previously observed slow cold-start has been fixed; prior measurements were not a controlled benchmark.

## 1.0.0 — WPF application foundation

- Migrated the active Windows application from C# WinForms to .NET 8 WPF.
- Rebuilt the main window, Settings navigation, four settings pages, typography, controls, surfaces, title-bar theme behavior, and accent palette system in a consistent Fluent style.
- Preserved mouse and keyboard repeat behavior, Win32 `SendInput`, `RegisterHotKey`, virtual-key values, global shortcut bindings, and the existing JSON preference format under `%LOCALAPPDATA%\AmonClicker`.
- Applied a centralized Segoe Fluent Icons font and consistent icon styling.
- Added a centralized Windows 11 Fluent motion system with shared hover, press, toggle, page, dialog, and window timings; cubic easing; WPF-native animations; and immediate state changes when motion is disabled.
- Added a persisted in-app motion preference and integrated the Windows client-area animation setting so reduced-motion policy disables transitions.
- Replaced message prompts with a shared Fluent Dialog window and applied immediate theme, accent, font-family, and text-size preference updates.
- Added a compact startup status window and a white-backed executable icon and UI logo tile.
- Previous validation inspected the main window and four Settings pages. Actual mouse/keyboard injection and transient Dialog/Tooltip animations were not exercised in that UI validation.
- A previous self-contained Windows x64 build measured about 24 seconds to the main window on one workstation. The timing was not controlled, and the startup status window appears after most .NET/WPF startup work; no startup-speed improvement is claimed.
