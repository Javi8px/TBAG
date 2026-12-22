# TBAG session notes (22 December 2026)

## Next step after PC restart
- User will restart the PC to test if tray right-click / tray panel is faster.
- If the tray right-click is still slow after restart, measure tray menu delay and check TBAG CPU use, topmost restore log lines, and Explorer health.

## Latest installed build
- Installed at `%ProgramFiles%\TBAG\TBAG.exe` (admin install); `dist\installer\TBAG-Setup.exe` is current.
- Tray/flyout slowness fix: taskbar scan cached (shortcut lists 60 s, app/shell lookups cached), scan every ~3 s and skipped while tray/Start active or menu busy; tray colour sampling only for SystemTray theme and off the UI thread; tick timer 30 ms; topmost check every 32 ticks.
- User settings: `PanelTheme=Taskbar`, `CustomPanelColor=#F2D9148F`, `HoverOpensGroups=true`, `ShowLabels=false`.
- Groups tree: Weravi Suite, Browsers, Launchers (contains Games), plus taskbar apps.

## Fixes in this session
- Hover label for Labels Off now draws inside the panel window (no popup window, no busy cursor/stutter).
- Dragging a whole group onto an app/group moves the group left or right instead of merging.
- Group name shows on hover for group tiles inside panels; nested panel still opens.
- Plus button has no white ring and a smaller plus, in panel and Settings preview.
- Installer wizard header uses TBAG logo (`Assets/installer-small.png`); Inno large image hidden.
- Installer prompts when TBAG is already installed: Yes = uninstall, No = update/reinstall, Cancel = close. Silent installs skip the prompt.
- Topmost check now every 16 ticks (~0.24 s instead of 0.12 s), skips while tray/Start surface is active, logs at most once per 5 s.
- Explorer was reset once; after that taskbar/tray responsiveness needs a post-restart check.
- Taskbar hover preview added: TBAG shows a DWM thumbnail preview above running app tiles on hover (PreviewWindow.xaml/.cs, AppLauncher.FindAppWindows). Tested with Spotify; multi-window and click-on-preview not tested.

## Build / install commands
- Build: `dotnet build TBAG.csproj -c Release -p:Platform=x64 --nologo`
- Publish: `rm -rf dist/TBAG; dotnet publish TBAG.csproj -c Release -p:Platform=x64 -r win-x64 --self-contained false -o dist/TBAG --nologo`
- Installer: `"/c/Program Files (x86)/Inno Setup 6/ISCC.exe" installer/TBAG.iss`
- Silent install: `dist\installer\TBAG-Setup.exe /VERYSILENT /SUPPRESSMSGBOXES /NORESTART /TASKS=startup`
- Launch installed: `%ProgramFiles%\TBAG\TBAG.exe`
- Log: `%LOCALAPPDATA%\TBAG\tbag.log`
