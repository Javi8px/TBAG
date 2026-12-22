using System.Drawing;
using System.Windows.Forms;

namespace TBAG;

/// <summary>Notification-area icon with Settings and Exit TBAG menu items.</summary>
internal sealed class TrayIcon : IDisposable
{
    private readonly NotifyIcon _notifyIcon;
    private readonly ContextMenuStrip _menu;
    private readonly Icon _icon;

    public TrayIcon(Action openSettings, Action exit)
    {
        _icon = LoadIcon();

        _menu = new ContextMenuStrip { ShowImageMargin = false };
        var settingsItem = new ToolStripMenuItem(Strings.T("tray_settings"));
        settingsItem.Click += (_, _) => openSettings();
        _menu.Items.Add(settingsItem);
        _menu.Items.Add(new ToolStripSeparator());
        var exitItem = new ToolStripMenuItem(Strings.T("tray_exit"));
        exitItem.Click += (_, _) => exit();
        _menu.Items.Add(exitItem);

        _notifyIcon = new NotifyIcon
        {
            Text = "TBAG - TaskBar App Groups",
            Icon = _icon,
            ContextMenuStrip = _menu,
            Visible = true,
        };
        _notifyIcon.DoubleClick += (_, _) => openSettings();
        Log.Info("Tray icon shown.");
    }

    private static Icon LoadIcon()
    {
        string path = Path.Combine(AppContext.BaseDirectory, "Assets", "TBAG.ico");
        if (File.Exists(path))
        {
            try
            {
                return new Icon(path, SystemInformation.SmallIconSize);
            }
            catch (Exception ex)
            {
                Log.Error("Could not load the tray icon file.", ex);
            }
        }

        string exe = StartupManager.ExecutablePath;
        if (File.Exists(exe))
        {
            try
            {
                return Icon.ExtractAssociatedIcon(exe) ?? SystemIcons.Application;
            }
            catch (Exception ex)
            {
                Log.Error("Could not extract the tray icon from the executable.", ex);
            }
        }
        return SystemIcons.Application;
    }


    public void Dispose()
    {
        _notifyIcon.Visible = false;
        _notifyIcon.Dispose();
        _menu.Dispose();
        _icon.Dispose();
    }
}
