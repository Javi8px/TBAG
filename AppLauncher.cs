using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;

namespace TBAG;

public sealed record AppWindowInfo(IntPtr Hwnd, string Title);

/// <summary>Launches an app, or brings its running window to the front.</summary>
public static class AppLauncher
{
    public static bool Invoke(AppInfo app)
    {
        try
        {
            if (app.Running)
            {
                IntPtr hwnd = FindBestWindow(app);
                if (hwnd != IntPtr.Zero && ActivateWindow(hwnd))
                {
                    Log.Info($"Activated {app.Name}.");
                    return true;
                }
            }

            if (!string.IsNullOrWhiteSpace(app.Aumid))
            {
                if (ActivateAumid(app.Aumid))
                {
                    Log.Info($"Activated packaged app {app.Name}.");
                    return true;
                }
            }

            if (!string.IsNullOrWhiteSpace(app.ShortcutPath) && File.Exists(app.ShortcutPath))
            {
                Process.Start(new ProcessStartInfo(app.ShortcutPath) { UseShellExecute = true })?.Dispose();
                Log.Info($"Launched shortcut for {app.Name}.");
                return true;
            }

            if (!string.IsNullOrWhiteSpace(app.ExePath) && File.Exists(app.ExePath))
            {
                var psi = new ProcessStartInfo(app.ExePath)
                {
                    UseShellExecute = true,
                    WorkingDirectory = Path.GetDirectoryName(app.ExePath) ?? "",
                };
                Process.Start(psi)?.Dispose();
                Log.Info($"Launched {app.Name}.");
                return true;
            }

            Log.Info($"No launch target for {app.Name} ({app.AppId}).");
            return false;
        }
        catch (Exception ex)
        {
            Log.Error($"Could not launch {app.Name}.", ex);
            return false;
        }
    }

    private static bool ActivateAumid(string aumid)
    {
        try
        {
            var manager = (Native.IApplicationActivationManager)new Native.ApplicationActivationManager();
            int hr = manager.ActivateApplication(aumid, null, 0, out _);
            Marshal.ReleaseComObject(manager);
            if (hr == 0) return true;
            Log.Error($"IApplicationActivationManager failed for {aumid} (HRESULT 0x{hr:X8}).");
        }
        catch (Exception ex)
        {
            Log.Error($"Packaged activation failed for {aumid}.", ex);
        }

        try
        {
            Process.Start(new ProcessStartInfo("explorer.exe", "shell:AppsFolder\\" + aumid)
            {
                UseShellExecute = true,
                CreateNoWindow = true,
            })?.Dispose();
            return true;
        }
        catch (Exception ex)
        {
            Log.Error($"Explorer fallback failed for {aumid}.", ex);
            return false;
        }
    }

    private sealed class WindowCandidate
    {
        public IntPtr Hwnd;
        public int Score;
        public int Order;
        public string Title = "";
    }

    /// <summary>Returns the visible top-level windows of an app, best match first, for taskbar hover previews.</summary>
    public static List<AppWindowInfo> FindAppWindows(AppInfo app, int max = 3)
    {
        var candidates = FindWindowCandidates(app);
        return candidates.Take(max).Select(c => new AppWindowInfo(c.Hwnd, string.IsNullOrWhiteSpace(c.Title) ? app.Name : c.Title)).ToList();
    }

    private static IntPtr FindBestWindow(AppInfo app)
    {
        var candidates = FindWindowCandidates(app);
        return candidates.Count == 0 ? IntPtr.Zero : candidates[0].Hwnd;
    }

    private static List<WindowCandidate> FindWindowCandidates(AppInfo app)
    {
        var candidates = new List<WindowCandidate>();
        int order = 0;
        string appName = TaskbarService.NormalizeForCompare(app.Name);
        string exePath = app.ExePath ?? "";
        string exeName = "";
        try
        {
            if (exePath.Length > 0) exeName = Path.GetFileName(exePath).ToLowerInvariant();
        }
        catch
        {
            // Ignore malformed paths.
        }

        uint myPid = (uint)Environment.ProcessId;
        Native.EnumWindows((hwnd, _) =>
        {
            try
            {
                if (!Native.IsWindowVisible(hwnd)) return true;
                if (Native.GetWindowTextLength(hwnd) == 0) return true;
                Native.GetWindowThreadProcessId(hwnd, out uint pid);
                if (pid == 0 || pid == myPid) return true;

                if (Native.DwmGetWindowAttribute(hwnd, Native.DWMWA_CLOAKED, out int cloaked, sizeof(int)) == 0 && cloaked != 0)
                {
                    return true;
                }

                var cls = new StringBuilder(128);
                Native.GetClassName(hwnd, cls, cls.Capacity);
                string clsName = cls.ToString();
                if (clsName is "Shell_TrayWnd" or "Shell_SecondaryTrayWnd" or "Progman" or "WorkerW" or "Windows.UI.Core.CoreWindow")
                {
                    return true;
                }

                string title = GetTitle(hwnd);
                if (title.Length == 0) return true;

                int score = 0;
                string titleNorm = TaskbarService.NormalizeForCompare(title);

                string? processPath = null;
                string? processName = null;
                try
                {
                    using var process = Process.GetProcessById((int)pid);
                    processName = process.ProcessName.ToLowerInvariant();
                    processPath = process.MainModule?.FileName;
                }
                catch
                {
                    // Protected or elevated process: title matching still works.
                }

                bool pathMatch = false;
                if (processPath is not null && exePath.Length > 0
                    && string.Equals(processPath, exePath, StringComparison.OrdinalIgnoreCase))
                {
                    pathMatch = true;
                    score += 40;
                }
                else if (exeName.Length > 0 && processName is not null && processName + ".exe" == exeName)
                {
                    pathMatch = true;
                    score += 40;
                }

                if (appName.Length >= 2)
                {
                    if (titleNorm == appName) score += 100;
                    else if (titleNorm.StartsWith(appName, StringComparison.Ordinal)) score += 70;
                    else if (titleNorm.Contains(appName, StringComparison.Ordinal)) score += 50;
                }

                // A path-only match is weak for browser-hosted apps (Chrome, Edge, Opera) because
                // several web apps share one browser process. Require a title match for those.
                bool browserHost = processName is "chrome" or "msedge" or "opera" or "brave" or "vivaldi" or "firefox";
                if (browserHost && !pathMatch)
                {
                    // Title matching alone is still useful (for example a PWA window title).
                }
                else if (browserHost && score == 40)
                {
                    score = 0;
                }
                else if (pathMatch)
                {
                    // The window title can differ from the app name (for example a Command Prompt
                    // window running a program). Trust the program path for non-browser apps.
                    score += 20;
                }

                if (score >= 50) candidates.Add(new WindowCandidate { Hwnd = hwnd, Score = score, Order = order++, Title = title });
                else order++;
            }
            catch
            {
                // Skip windows that disappear during enumeration.
            }
            return true;
        }, IntPtr.Zero);

        candidates.Sort((a, b) =>
        {
            int byScore = b.Score.CompareTo(a.Score);
            return byScore != 0 ? byScore : a.Order.CompareTo(b.Order);
        });
        return candidates;
    }

    private static string GetTitle(IntPtr hwnd)
    {
        int len = Native.GetWindowTextLength(hwnd);
        if (len <= 0) return "";
        var sb = new StringBuilder(len + 2);
        Native.GetWindowText(hwnd, sb, sb.Capacity);
        return sb.ToString();
    }

    /// <summary>Raises a window temporarily for a hover peek without activating it.</summary>
    public static (IntPtr PreviousAbove, bool WasIconic) PeekWindow(IntPtr hwnd)
    {
        if (!Native.IsWindow(hwnd)) return (IntPtr.Zero, false);
        bool wasIconic = Native.IsIconic(hwnd);
        // Remember the normal window above this one; skip topmost windows such as TBAG's own strip.
        IntPtr above = Native.GetWindow(hwnd, Native.GW_HWNDPREV);
        while (above != IntPtr.Zero)
        {
            long ex = Native.GetWindowLongPtr(above, Native.GWL_EXSTYLE).ToInt64();
            if ((ex & Native.WS_EX_TOPMOST) == 0) break;
            above = Native.GetWindow(above, Native.GW_HWNDPREV);
        }
        if (wasIconic) Native.ShowWindow(hwnd, Native.SW_SHOWNOACTIVATE);
        Native.SetWindowPos(hwnd, Native.HWND_TOP, 0, 0, 0, 0,
            Native.SWP_NOMOVE | Native.SWP_NOSIZE | Native.SWP_NOACTIVATE | Native.SWP_SHOWWINDOW);
        return (above, wasIconic);
    }

    /// <summary>Releases a hover peek: restores its z-order position, or minimizes it again.</summary>
    public static void EndPeek(IntPtr hwnd, IntPtr previousAbove, bool wasIconic)
    {
        if (hwnd == IntPtr.Zero || !Native.IsWindow(hwnd)) return;
        if (wasIconic)
        {
            Native.ShowWindow(hwnd, Native.SW_MINIMIZE);
            return;
        }
        IntPtr insertAfter = previousAbove != IntPtr.Zero && Native.IsWindow(previousAbove) ? previousAbove : Native.HWND_TOP;
        Native.SetWindowPos(hwnd, insertAfter, 0, 0, 0, 0,
            Native.SWP_NOMOVE | Native.SWP_NOSIZE | Native.SWP_NOACTIVATE);
    }

    public static bool ActivateWindow(IntPtr hwnd)
    {
        if (!Native.IsWindow(hwnd)) return false;

        if (Native.IsIconic(hwnd)) Native.ShowWindow(hwnd, Native.SW_RESTORE);

        IntPtr foreground = Native.GetForegroundWindow();
        if (foreground == hwnd) return true;

        uint fgThread = foreground == IntPtr.Zero ? 0 : Native.GetWindowThreadProcessId(foreground, out _);
        uint thisThread = Native.GetCurrentThreadId();
        bool attached = false;
        if (fgThread != 0 && fgThread != thisThread)
        {
            attached = Native.AttachThreadInput(thisThread, fgThread, true);
        }

        try
        {
            Native.BringWindowToTop(hwnd);
            Native.SetForegroundWindow(hwnd);
            if (Native.GetForegroundWindow() != hwnd)
            {
                // Tap Alt to release the foreground lock, then try once more.
                Native.keybd_event(Native.VK_MENU, 0, 0, UIntPtr.Zero);
                Native.keybd_event(Native.VK_MENU, 0, Native.KEYEVENTF_KEYUP, UIntPtr.Zero);
                Native.SetForegroundWindow(hwnd);
            }
            if (Native.GetForegroundWindow() != hwnd)
            {
                Native.SwitchToThisWindow(hwnd, true);
            }
        }
        finally
        {
            if (attached) Native.AttachThreadInput(thisThread, fgThread, false);
        }

        return Native.GetForegroundWindow() == hwnd;
    }
}
