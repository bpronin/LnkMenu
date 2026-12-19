# LnkMenu

Windows system-tray app that turns a folder of `.lnk` shortcuts into a nested right-click menu.

## Features

- **Tray menu from shortcuts** — right-click the tray icon to open a menu built from `.lnk` files
- **Folders as submenus** — subfolders under the shortcuts root become nested menu items
- **Open folder quickly** — left-click the tray icon to open the shortcuts folder in Explorer
- **Shortcut icons** — optional icons next to menu items (configurable)
- **Theme-aware tray icon** — hamburger icon adapts to light/dark Windows taskbar
- **Fluent UI** — uses Windows 11 Fluent theme accents and light/dark styles

## Requirements

- Windows 10/11
- [.NET 10](https://dotnet.microsoft.com/download) SDK (to build)

## Build & run

```bash
dotnet build LnkMenu/LnkMenu.csproj
dotnet run --project LnkMenu/LnkMenu.csproj
```

## Usage

1. Start LnkMenu — a hamburger icon appears in the system tray.
2. Put `.lnk` shortcuts in the shortcuts root folder (default: `MenuData` next to the app).
3. Use subfolders for groups (e.g. `MenuData/Audio/...`).
4. Right-click the tray icon to launch items; left-click to open the folder; choose **Выйти** to quit.

## Configuration

Settings are stored in `settings.json` beside the executable:

```json
{
  "ShortcutsRootPath": "MenuData",
  "ShowShortcutIcons": true
}
```

| Setting | Description |
|---|---|
| `ShortcutsRootPath` | Folder scanned for `.lnk` files and subfolders |
| `ShowShortcutIcons` | Show associated icons in the menu |

## Stack

- C# / WPF (`net10.0-windows`)
- [Hardcodet.NotifyIcon.Wpf](https://github.com/hardcodet/wpf-notifyicon)
