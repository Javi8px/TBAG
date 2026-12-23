![TBAG installer](media/installergif.gif)
![TBAG app groups on the taskbar](media/appgroupgif_blurred.gif)
![TBAG group panels](media/appgroup2gif_blurred.gif)
![TBAG settings](media/settingsgif.gif)
![TBAG settings in English](media/settingsenglishgif.gif)

# TBAG - TaskBar App Groups

TBAG adds app groups to the Windows taskbar. It shows every app button that is currently on the
taskbar. Drag one app icon onto another app icon, and TBAG replaces them with a rounded-square
group tile. Click or hover the group tile to open a square panel with the app icons together.

No management window is needed for daily use: the taskbar strip **is** the interface. An optional
Settings window (tray icon > **Settings**) holds the panel theme, Start with Windows, and a group
organizer.

## Install

[Download TBAG for Windows](https://github.com/Javi8px/TBAG/releases/latest/download/TBAG-Setup.exe) (about 37 MB), or run `dist\installer\TBAG-Setup.exe` and follow the installer. It installs TBAG in
`%ProgramFiles%\TBAG` (this needs administrator rights), adds Start Menu shortcuts, and offers
these options:

- **Start TBAG automatically when Windows starts** - checked by default.
- **Create a desktop shortcut** - unchecked by default.

TBAG is published without the .NET runtime, so the installer stays small. If the PC does not have
the **.NET Desktop Runtime 10 (x64)** yet, the installer downloads it from Microsoft (about 60 MB)
and installs it first. That needs internet access and one administrator prompt. Without internet,
install the runtime from https://dotnet.microsoft.com/download/dotnet/10.0 and run the TBAG
installer again.

At the end you can start TBAG directly. TBAG then shows an icon in the notification area (system
tray). Right-click that icon to:

- open **Settings** (panel theme, Mouse hover, Start with Windows, Organize groups), or
- choose **Exit TBAG**.

The tray icon may be in the hidden-icons popup first. Open that popup from the taskbar chevron
to see it, or drag it onto the taskbar to keep it visible.

Uninstall TBAG from Windows Settings > Apps, or from the **Uninstall TBAG** Start Menu shortcut.
The uninstaller stops TBAG and removes the startup entry.

## Run from folder

The ready-to-run build is also in `dist\TBAG\`. Start it with:

```powershell
dist\TBAG\TBAG.exe
```

TBAG is unpackaged and includes the Windows App SDK, so the folder runs without installing
anything else, but it needs the .NET Desktop Runtime 10 (x64) on the PC. It starts with the strip
on the taskbar app-button area.

To exit TBAG, right-click its tray icon and choose **Exit TBAG**, or right-click a group tile and
choose **Exit TBAG**. The real Windows taskbar returns exactly as it was.

## Use

| Action | Result |
| --- | --- |
| Drag an app icon onto another app icon on the strip | Creates a new group with both apps; the square panel opens |
| Drag an app icon onto a group tile, or onto an open group panel | Adds the app to that group |
| Drag one group tile onto another group tile | Creates a nested group |
| Hover a group tile for a moment, or click it | Opens the group panel; hover a nested group inside it to open the child panel |
| Click an app icon | Focuses the running window, or launches the app when it is not running |
| Right-click an app icon | Shows the regular Windows taskbar menu for that app (jump list, pin/unpin, close) |
| Shift + right-click an app icon | TBAG menu: **Open**, **Remove from group** (inside a group), **Exit TBAG** |
| Click the small **+** button at the top-right of a group panel | Adds shortcuts, `.exe` programs, or any files to that group (you can select several) |
| Right-click a group tile | **Open group**, **Ungroup**, **Exit TBAG** |
| Right-click the tray icon | **Settings**, **Exit TBAG** |

While dragging, the source icon dims, a small bubble follows the cursor, and a white ring marks the
target. The panel opens above the group tile and closes when the pointer leaves it.

Every group panel shows its name at the top. To change it, click the name, edit the text directly in
the panel, and press Enter (Escape cancels). The name is saved in `groups.json` and stays after a
restart. New groups start as `Group 1`, `Group 2`, and so on until you rename them.

Items added with **+** keep their own icon and launch target. Shortcuts open their target, programs
start normally, and other files open with their default Windows app. Custom file items stay in
their group even when they are not on the real taskbar.

## Settings

Right-click the tray icon and choose **Settings**. The window uses a dark Windows Settings-style title
bar. Changes apply immediately and are saved.

- **Theme** - choose the background colour of the group panels:
  - **Follow the taskbar shell** (default): samples the taskbar background, so the panels match it
    (black on a black taskbar, for example).
  - **Follow System Tray panel (^)**: matches the hidden-icons overflow panel. TBAG samples the
    panel colour as soon as that panel is open; before that it uses the taskbar colour.
  - **Follow Windows theme (light or dark)**: automatically uses the Windows light or dark setting.
  - **Light** or **Dark**: always use that panel colour.
  - **Transparent**: a see-through glass panel that shows the desktop behind it.
  - **Own panel colour**: opens a colour picker with alpha, so you can pick any colour and
    transparency.
- **Mouse hover** - **Open groups on hover** (default on). When off, hovering a group shows only its
  name as a normal Windows tooltip; click the group to open its panel.
- **Startup** - a **Start with Windows** switch, the same setting as the tray menu item.
- **Organize groups** - shows every group you made (nested groups are indented) as a preview
  of its panel: the same title and app icons with the current panel colours. Group cards arrange
  in 2 to 4 columns depending on the width of the Settings window. Click the group
  name or the pencil in the preview to rename it (press Enter or click elsewhere). Right-click an
  app in the preview and choose **Remove from group** to move it back to the taskbar strip, or
  **Ungroup all** to move all of the group's items up one level. These are the same actions as on
  the taskbar, for when you do not want to change the groups on the strip itself.

## How it works

TBAG does not modify the Windows taskbar, its pins, or its shortcuts - Windows blocks third-party
apps from injecting buttons into it. Instead, TBAG:

1. Reads the live taskbar buttons with UI Automation, including each app's name, launch target,
   running state, and icon.
2. Covers the taskbar app-button area with its own WinUI 3 strip that mirrors those buttons, while
   Start, Search, and the system tray stay real.
3. Draws the group panels above the strip as borderless, topmost rounded popups.

Icons are cached at up to 256x256 and decoded to their exact on-screen pixel size, with the dock
icons at the native 24px taskbar size, so the strip looks as sharp as the real taskbar. Shortcut
icons are extracted from the shortcut's own icon file, without the shortcut-arrow badge.

A background scan keeps the strip in sync with the taskbar: new taskbar apps appear at the end,
removed ungrouped apps disappear, and grouped apps stay grouped (they keep their saved launch and
icon data even when their window is closed). TBAG also re-asserts its topmost style so the real
taskbar cannot cover the strip.

TBAG stores its layout in these files:

| Path | Contents |
| --- | --- |
| `%LOCALAPPDATA%\TBAG\groups.json` | Group tree and saved app launch/icon data |
| `%LOCALAPPDATA%\TBAG\settings.json` | Panel theme, custom panel colour, and mouse hover setting |
| `%LOCALAPPDATA%\TBAG\icons\` | Cached PNG icons |
| `%LOCALAPPDATA%\TBAG\tbag.log` | Scan, drop, launch, settings, and error log |

The only registry entry is optional: when **Start with Windows** is on, TBAG writes
`HKCU\Software\Microsoft\Windows\CurrentVersion\Run` value `TBAG`. Turning the option off, or
uninstalling TBAG, removes that value.

Delete `groups.json` while TBAG is not running to start again with all apps ungrouped.

## Limits

- Windows does not allow a normal app to host drag-and-drop on the native taskbar buttons, so
  drag-to-group works on TBAG's strip, not on the real taskbar's buttons. Start, Search, the tray,
  jump lists, window thumbnails, and taskbar badges remain outside TBAG.
- TBAG overlays the taskbar app area; it does not replace the taskbar. A Windows update that
  changes the taskbar's UI Automation structure may require an update to the scanner.
- Built for Windows 11 x64. Verified on a single 3440x1440 display at 100% scaling; other scaling
  levels, display arrangements, and taskbar positions are not verified.
- The single-instance guard keeps one TBAG running per user session.
- A taskbar button whose app exposes no launch target or icon through the shell (for example a
  browser picker pinned to the taskbar) appears as a letter tile and may not launch.

## Build

Requirements: Windows 11 x64 and the .NET 10 SDK. NuGet restores the Windows App SDK and WinUI
packages.

```powershell
# Debug build
dotnet build TBAG.csproj -c Debug -p:Platform=x64

# Release folder without the .NET runtime (dist\TBAG\TBAG.exe) - needs .NET Desktop Runtime 10
# Delete dist\TBAG first so old self-contained runtime files are not left behind.
dotnet publish TBAG.csproj -c Release -p:Platform=x64 -r win-x64 --self-contained false -o dist\TBAG

# Installer (dist\installer\TBAG-Setup.exe); requires Inno Setup 6
& "C:\Program Files (x86)\Inno Setup 6\ISCC.exe" installer\TBAG.iss
```

Close a running `TBAG.exe` before building, because it locks its output files. Build the release
folder before the installer, because the installer packages `dist\TBAG\`.

## Project layout

| File | Role |
| --- | --- |
| `App.xaml`, `App.xaml.cs` | App startup, dark theme, single-instance mutex |
| `TrayIcon.cs` | Notification-area icon and its Settings / Exit menu |
| `SettingsWindow.xaml(.cs)` | Settings window: theme picker, startup switch, group organizer |
| `ThemeManager.cs` | Panel theme modes, colour resolution, and `settings.json` model |
| `StartupManager.cs` | Reads and writes the per-user startup entry |
| `DockWindow.xaml(.cs)` | Taskbar strip window and tile hit areas |
| `GroupWindow.xaml(.cs)` | Rounded group panel window, theme colours, inline title editing, and the **+** button |
| `GhostWindow.xaml(.cs)` | Click-through icon bubble shown while dragging |
| `ItemVisual.cs` | Tile visuals: icons, hover ring, drop ring, running dot, group composite |
| `TbagController.cs` | Scan loop, drag/drop, panels, context menus, file picker, settings, persistence wiring |
| `TaskbarService.cs` | UI Automation taskbar scan and app resolution |
| `IconService.cs` | Icon extraction, cache, and validation |
| `AppLauncher.cs` | Focuses a running window or launches an AUMID, shortcut, executable, or file |
| `TbagStore.cs`, `Models.cs` | `groups.json` and `settings.json` load/save, reconcile with live taskbar, custom file items, node model |
| `Native.cs` | Win32 COM, P/Invoke, window chrome, topmost helpers, taskbar right-click forwarding |
| `Log.cs` | Small rotating log file |
| `installer\TBAG.iss` | Inno Setup installer script; downloads .NET Desktop Runtime 10 when it is missing |

## License

MIT License. See [LICENSE](LICENSE).
