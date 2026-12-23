using System.Runtime.InteropServices;
using System.Text;

namespace TBAG;

public static class Native
{
    // ---- Window / taskbar helpers ---------------------------------------------------------

    public const int GWL_EXSTYLE = -20;
    public const long WS_EX_TOOLWINDOW = 0x00000080L;
    public const long WS_EX_TOPMOST = 0x00000008L;
    public const long WS_EX_NOACTIVATE = 0x08000000L;
    public const long WS_EX_TRANSPARENT = 0x00000020L;

    public const uint SWP_NOSIZE = 0x0001;
    public const uint SWP_NOMOVE = 0x0002;
    public const uint SWP_NOZORDER = 0x0004;
    public const uint SWP_NOACTIVATE = 0x0010;
    public const uint SWP_SHOWWINDOW = 0x0040;
    public const uint GW_HWNDPREV = 3;
    public const uint GW_OWNER = 4;
    public const int GWLP_HWNDPARENT = -8;
    public static readonly IntPtr HWND_TOPMOST = new(-1);
    public static readonly IntPtr HWND_TOP = IntPtr.Zero;

    public const int SW_HIDE = 0;
    public const int SW_SHOWNOACTIVATE = 4;
    public const int SW_MINIMIZE = 6;
    public const int SW_SHOWNA = 8;
    public const int SW_RESTORE = 9;
    public const int SW_SHOW = 5;

    public const int DWMWA_CLOAKED = 14;

    public const int VK_LBUTTON = 0x01;
    public const int VK_RBUTTON = 0x02;
    public const int VK_SHIFT = 0x10;
    public const int KEYEVENTF_KEYUP = 0x0002;
    public const byte VK_MENU = 0x12;
    public const uint MOUSEEVENTF_RIGHTDOWN = 0x0008;
    public const uint MOUSEEVENTF_RIGHTUP = 0x0010;

    [StructLayout(LayoutKind.Sequential)]
    public struct RECT
    {
        public int Left, Top, Right, Bottom;
        public int Width => Right - Left;
        public int Height => Bottom - Top;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct POINT
    {
        public int X, Y;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct SIZE
    {
        public int cx, cy;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct DWM_THUMBNAIL_PROPERTIES
    {
        public uint dwFlags;
        public RECT rcDestination;
        public RECT rcSource;
        public byte opacity;
        [MarshalAs(UnmanagedType.Bool)] public bool fVisible;
        [MarshalAs(UnmanagedType.Bool)] public bool fSourceClientAreaOnly;
    }

    public const uint DWM_TNP_RECTDESTINATION = 0x00000001;
    public const uint DWM_TNP_OPACITY = 0x00000004;
    public const uint DWM_TNP_VISIBLE = 0x00000008;
    public const uint DWM_TNP_SOURCECLIENTAREAONLY = 0x00000010;

    [DllImport("dwmapi.dll")]
    public static extern int DwmRegisterThumbnail(IntPtr destination, IntPtr source, out IntPtr thumbnail);

    [DllImport("dwmapi.dll")]
    public static extern int DwmUnregisterThumbnail(IntPtr thumbnail);

    [DllImport("dwmapi.dll")]
    public static extern int DwmUpdateThumbnailProperties(IntPtr thumbnail, ref DWM_THUMBNAIL_PROPERTIES properties);

    [DllImport("dwmapi.dll")]
    public static extern int DwmQueryThumbnailSourceSize(IntPtr thumbnail, out SIZE size);

    public const uint MONITOR_DEFAULTTONEAREST = 2;
    public const uint MONITORINFOF_PRIMARY = 1;
    public const int MDT_EFFECTIVE_DPI = 0;

    [StructLayout(LayoutKind.Sequential)]
    public struct MONITORINFO
    {
        public int cbSize;
        public RECT rcMonitor;
        public RECT rcWork;
        public uint dwFlags;
    }

    [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    public static extern IntPtr FindWindow(string? className, string? windowName);

    [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    public static extern IntPtr FindWindowEx(IntPtr parent, IntPtr after, string? className, string? windowName);

    [DllImport("user32.dll")]
    public static extern bool GetWindowRect(IntPtr hwnd, out RECT rect);

    [DllImport("user32.dll")]
    public static extern bool GetClientRect(IntPtr hwnd, out RECT rect);

    [DllImport("user32.dll")]
    public static extern bool SetWindowPos(IntPtr hwnd, IntPtr insertAfter, int x, int y, int cx, int cy, uint flags);

    [DllImport("user32.dll")]
    public static extern IntPtr GetWindow(IntPtr hwnd, uint cmd);

    [DllImport("user32.dll", EntryPoint = "GetWindowBand")]
    private static extern bool GetWindowBand(IntPtr hwnd, out uint band);

    [DllImport("user32.dll")]
    public static extern bool ShowWindow(IntPtr hwnd, int cmd);

    [DllImport("user32.dll")]
    public static extern bool ShowWindowAsync(IntPtr hwnd, int cmd);

    [DllImport("user32.dll")]
    public static extern bool IsWindowVisible(IntPtr hwnd);

    [DllImport("user32.dll")]
    public static extern bool IsWindow(IntPtr hwnd);

    [DllImport("user32.dll")]
    public static extern bool PostMessage(IntPtr hwnd, uint msg, IntPtr wParam, IntPtr lParam);

    public const uint WM_CLOSE = 0x0010;

    [DllImport("user32.dll")]
    public static extern bool EnableWindow(IntPtr hwnd, bool enable);

    [DllImport("user32.dll")]
    public static extern bool IsIconic(IntPtr hwnd);

    [DllImport("user32.dll")]
    public static extern bool SetForegroundWindow(IntPtr hwnd);

    [DllImport("user32.dll")]
    public static extern bool BringWindowToTop(IntPtr hwnd);

    [DllImport("user32.dll")]
    public static extern IntPtr GetForegroundWindow();

    [DllImport("user32.dll")]
    public static extern uint GetWindowThreadProcessId(IntPtr hwnd, out uint processId);

    [DllImport("user32.dll")]
    public static extern bool AttachThreadInput(uint idAttach, uint idAttachTo, bool attach);

    [DllImport("kernel32.dll")]
    public static extern uint GetCurrentThreadId();

    [DllImport("user32.dll")]
    public static extern void SwitchToThisWindow(IntPtr hwnd, bool altTab);

    [DllImport("user32.dll")]
    public static extern void keybd_event(byte virtualKey, byte scanCode, uint flags, UIntPtr extraInfo);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    public static extern int GetWindowText(IntPtr hwnd, StringBuilder text, int maxCount);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    public static extern int GetWindowTextLength(IntPtr hwnd);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    public static extern int GetClassName(IntPtr hwnd, StringBuilder text, int maxCount);

    [DllImport("user32.dll")]
    public static extern bool GetCursorPos(out POINT point);

    [DllImport("user32.dll")]
    public static extern IntPtr WindowFromPoint(POINT point);

    [DllImport("user32.dll")]
    public static extern bool SetCursorPos(int x, int y);

    [DllImport("user32.dll")]
    public static extern void mouse_event(uint flags, uint dx, uint dy, uint data, UIntPtr extraInfo);

    [DllImport("user32.dll")]
    public static extern short GetAsyncKeyState(int virtualKey);

    [DllImport("user32.dll")]
    public static extern IntPtr GetWindowLongPtr(IntPtr hwnd, int index);

    [DllImport("user32.dll")]
    public static extern IntPtr SetWindowLongPtr(IntPtr hwnd, int index, IntPtr value);

    [DllImport("user32.dll")]
    public static extern uint GetDpiForWindow(IntPtr hwnd);

    [DllImport("user32.dll")]
    public static extern IntPtr MonitorFromWindow(IntPtr hwnd, uint flags);

    [DllImport("user32.dll")]
    public static extern IntPtr MonitorFromPoint(POINT pt, uint flags);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    public static extern bool GetMonitorInfo(IntPtr monitor, ref MONITORINFO info);

    [DllImport("user32.dll")]
    public static extern IntPtr GetDC(IntPtr hwnd);

    [DllImport("user32.dll")]
    public static extern int ReleaseDC(IntPtr hwnd, IntPtr dc);

    [DllImport("gdi32.dll")]
    public static extern uint GetPixel(IntPtr dc, int x, int y);

    [DllImport("dwmapi.dll")]
    public static extern int DwmGetWindowAttribute(IntPtr hwnd, int attribute, out int value, int size);

    [DllImport("dwmapi.dll")]
    public static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int value, int size);

    public delegate bool EnumWindowsProc(IntPtr hwnd, IntPtr lParam);

    [DllImport("user32.dll")]
    public static extern bool EnumWindows(EnumWindowsProc callback, IntPtr lParam);

    public static bool IsKeyDown(int virtualKey) => (GetAsyncKeyState(virtualKey) & 0x8000) != 0;

    /// <summary>Reads a screen pixel color. Returns null when the pixel cannot be read.</summary>
    public static Windows.UI.Color? GetScreenPixel(int x, int y)
    {
        IntPtr dc = GetDC(IntPtr.Zero);
        if (dc == IntPtr.Zero) return null;
        try
        {
            uint c = GetPixel(dc, x, y);
            if (c == 0xFFFFFFFF) return null;
            return Windows.UI.Color.FromArgb(255, (byte)(c & 0xFF), (byte)((c >> 8) & 0xFF), (byte)((c >> 16) & 0xFF));
        }
        finally
        {
            ReleaseDC(IntPtr.Zero, dc);
        }
    }

    public static POINT CursorPosition()
    {
        GetCursorPos(out var p);
        return p;
    }

    /// <summary>True when the window is hidden from the desktop (for example a closed jump list).</summary>
    public static bool IsWindowCloaked(IntPtr hwnd)
    {
        if (hwnd == IntPtr.Zero) return true;
        try
        {
            if (DwmGetWindowAttribute(hwnd, DWMWA_CLOAKED, out int cloaked, sizeof(int)) != 0) return false;
            return cloaked != 0;
        }
        catch
        {
            return false;
        }
    }

    /// <summary>Returns the taskbar jump list window above a taskbar button, or zero if it is not open.</summary>
    public static IntPtr FindJumpListAbove(int buttonCenterX, int taskbarTopY)
    {
        for (int depth = 12; depth <= 90; depth += 12)
        {
            IntPtr hwnd = WindowFromPoint(new POINT { X = buttonCenterX, Y = taskbarTopY - depth });
            if (hwnd == IntPtr.Zero) continue;
            var cls = new StringBuilder(64);
            if (GetClassName(hwnd, cls, cls.Capacity) > 0 && cls.ToString() == "Windows.UI.Core.CoreWindow")
                return hwnd;
        }
        return IntPtr.Zero;
    }

    /// <summary>Sends a real right-click at one screen point, as the user's mouse would.</summary>
    public static void RightClickAt(int x, int y)
    {
        SetCursorPos(x, y);
        Thread.Sleep(15);
        mouse_event(MOUSEEVENTF_RIGHTDOWN, 0, 0, 0, UIntPtr.Zero);
        Thread.Sleep(25);
        mouse_event(MOUSEEVENTF_RIGHTUP, 0, 0, 0, UIntPtr.Zero);
    }

    /// <summary>Removes the thin DWM border that OverlappedPresenter still draws on Windows 11.</summary>
    public const int GWL_STYLE = -16;
    public const uint SWP_FRAMECHANGED = 0x0020;

    /// <summary>Forces a plain popup frame with no caption, system menu or thick frame.</summary>
    /// <summary>True when the real taskbar is in front of the given window in the topmost band.</summary>
    public static bool IsTaskbarAbove(IntPtr hwnd)
    {
        IntPtr tray = FindWindow("Shell_TrayWnd", null);
        if (tray == IntPtr.Zero || tray == hwnd) return false;
        for (IntPtr cur = GetWindow(hwnd, GW_HWNDPREV); cur != IntPtr.Zero; cur = GetWindow(cur, GW_HWNDPREV))
        {
            if (cur == tray) return true;
        }
        return false;
    }

    /// <summary>
    /// Keeps the taskbar strip owned by Shell_TrayWnd. When the Start menu or a shell flyout
    /// lifts the taskbar to a higher window band, Windows lifts owned windows with it.
    /// Only attach while the taskbar is in the normal desktop band; otherwise the link is useless.
    /// </summary>
    public static void EnsureDockOwnedByTaskbar(IntPtr hwnd)
    {
        IntPtr tray = FindWindow("Shell_TrayWnd", null);
        if (tray == IntPtr.Zero || !IsWindowVisible(tray)) return;
        if (GetWindow(hwnd, GW_OWNER) == tray) return;
        try
        {
            if (!GetWindowBand(tray, out uint band) || band != 1) return;
        }
        catch (EntryPointNotFoundException)
        {
        }
        SetWindowLongPtr(hwnd, GWLP_HWNDPARENT, tray);
    }

    /// <summary>
    /// Re-asserts topmost and tool-window styles, and raises the window above the real taskbar
    /// when Windows has placed the taskbar in front. Returns true if anything was fixed.
    /// </summary>
    public static bool EnsureTopmost(IntPtr hwnd)
    {
        if (hwnd == IntPtr.Zero || !IsWindowVisible(hwnd)) return false;
        long ex = GetWindowLongPtr(hwnd, GWL_EXSTYLE).ToInt64();
        bool fixedIt = false;
        if ((ex & WS_EX_TOOLWINDOW) == 0)
        {
            MakeToolWindow(hwnd);
            fixedIt = true;
        }
        bool topmostDropped = (ex & WS_EX_TOPMOST) == 0;
        bool taskbarAbove = IsTaskbarAbove(hwnd);
        if (taskbarAbove && (TaskbarInHigherBand(hwnd) || IsShellSurfaceActive()))
        {
            // The Start menu lifts the taskbar to a higher band, and the tray flyout or tray menu
            // temporarily raises the taskbar above us. Do not fight either one with SetWindowPos.
            taskbarAbove = false;
        }
        if (topmostDropped || taskbarAbove)
        {
            SetWindowPos(hwnd, HWND_TOPMOST, 0, 0, 0, 0, SWP_NOMOVE | SWP_NOSIZE | SWP_NOACTIVATE);
            fixedIt = true;
        }
        return fixedIt;
    }

    public static bool IsShellSurfaceActive()
    {
        IntPtr overflow = FindWindow("TopLevelWindowForOverflowXamlIsland", null);
        if (overflow == IntPtr.Zero) overflow = FindWindow("NotifyIconOverflowWindow", null);
        if (overflow != IntPtr.Zero && IsWindowVisible(overflow) && !IsWindowCloaked(overflow)) return true;

        IntPtr fg = GetForegroundWindow();
        if (fg == IntPtr.Zero) return false;
        var cls = new StringBuilder(64);
        if (GetClassName(fg, cls, cls.Capacity) <= 0) return false;
        string name = cls.ToString();
        return name == "Shell_TrayWnd" || name == "Shell_SecondaryTrayWnd" ||
               name == "TopLevelWindowForOverflowXamlIsland" || name == "NotifyIconOverflowWindow";
    }

    private static bool TaskbarInHigherBand(IntPtr hwnd)
    {
        try
        {
            IntPtr tray = FindWindow("Shell_TrayWnd", null);
            if (tray == IntPtr.Zero) return false;
            if (!GetWindowBand(hwnd, out uint mine) || !GetWindowBand(tray, out uint trayBand)) return false;
            return trayBand > mine;
        }
        catch (EntryPointNotFoundException)
        {
            return false;
        }
    }

    public static void MakeBorderlessPopup(IntPtr hwnd)
    {
        uint style = unchecked((uint)GetWindowLongPtr(hwnd, GWL_STYLE).ToInt64());
        const uint WS_POPUP = 0x80000000;
        const uint WS_CAPTION = 0x00C00000;
        const uint WS_THICKFRAME = 0x00040000;
        const uint WS_BORDER = 0x00800000;
        const uint WS_DLGFRAME = 0x00400000;
        const uint WS_SYSMENU = 0x00080000;
        const uint WS_MINIMIZEBOX = 0x00020000;
        const uint WS_MAXIMIZEBOX = 0x00010000;
        style &= ~(WS_CAPTION | WS_THICKFRAME | WS_BORDER | WS_DLGFRAME | WS_SYSMENU | WS_MINIMIZEBOX | WS_MAXIMIZEBOX);
        style |= WS_POPUP;
        SetWindowLongPtr(hwnd, GWL_STYLE, new IntPtr(unchecked((int)style)));
        SetWindowPos(hwnd, IntPtr.Zero, 0, 0, 0, 0, SWP_NOMOVE | SWP_NOSIZE | SWP_NOZORDER | SWP_NOACTIVATE | SWP_FRAMECHANGED);
    }

    public static void RemoveWindowBorder(IntPtr hwnd)
    {
        // DoNotRound also removes the thin system outline; the XAML card draws its own rounding.
        int doNotRound = 1; // DWMWCP_DONOTROUND
        DwmSetWindowAttribute(hwnd, 33, ref doNotRound, sizeof(int)); // DWMWA_WINDOW_CORNER_PREFERENCE
        int none = unchecked((int)0xFFFFFFFE); // DWMWA_COLOR_NONE
        DwmSetWindowAttribute(hwnd, 34, ref none, sizeof(int)); // DWMWA_BORDER_COLOR
    }

    public static void MakeToolWindow(IntPtr hwnd)
    {
        long style = GetWindowLongPtr(hwnd, GWL_EXSTYLE).ToInt64();
        style |= WS_EX_TOOLWINDOW;
        SetWindowLongPtr(hwnd, GWL_EXSTYLE, new IntPtr(style));
    }

    public static void AddExStyle(IntPtr hwnd, long bits)
    {
        long style = GetWindowLongPtr(hwnd, GWL_EXSTYLE).ToInt64();
        SetWindowLongPtr(hwnd, GWL_EXSTYLE, new IntPtr(style | bits));
    }

    public static void RemoveExStyle(IntPtr hwnd, long bits)
    {
        long style = GetWindowLongPtr(hwnd, GWL_EXSTYLE).ToInt64();
        SetWindowLongPtr(hwnd, GWL_EXSTYLE, new IntPtr(style & ~bits));
    }

    /// <summary>
    /// Samples the currently open hidden-icons overflow panel (the taskbar ^ flyout).
    /// The panel background is the most common solid colour in an inset grid of the flyout.
    /// </summary>
    public static bool TrySampleOverflowColor(out byte r, out byte g, out byte b)
    {
        r = g = b = 0;
        IntPtr hwnd = FindWindow("TopLevelWindowForOverflowXamlIsland", null);
        if (hwnd == IntPtr.Zero) hwnd = FindWindow("NotifyIconOverflowWindow", null);
        if (hwnd == IntPtr.Zero || !IsWindowVisible(hwnd)) return false;
        int cloaked = 0;
        DwmGetWindowAttribute(hwnd, DWMWA_CLOAKED, out cloaked, sizeof(int));
        if (cloaked != 0) return false;
        if (!GetWindowRect(hwnd, out RECT rect) || rect.Width < 40 || rect.Height < 40) return false;

        IntPtr dc = GetDC(IntPtr.Zero);
        if (dc == IntPtr.Zero) return false;
        try
        {
            var counts = new Dictionary<int, int>();
            int insetX = Math.Max(8, rect.Width / 12);
            int insetY = Math.Max(8, rect.Height / 12);
            int total = 0;
            for (int y = rect.Top + insetY; y <= rect.Bottom - insetY; y += 6)
            {
                for (int x = rect.Left + insetX; x <= rect.Right - insetX; x += 6)
                {
                    uint color = GetPixel(dc, x, y);
                    if (color == 0xFFFFFFFF) continue;
                    int key = (int)(color & 0xFFFFFF);
                    counts.TryGetValue(key, out int count);
                    counts[key] = count + 1;
                    total++;
                }
            }
            if (total == 0) return false;
            int bestKey = 0;
            int bestCount = 0;
            foreach (var pair in counts)
            {
                if (pair.Value > bestCount)
                {
                    bestCount = pair.Value;
                    bestKey = pair.Key;
                }
            }
            // The flyout background must clearly dominate; otherwise the flyout is not ready yet.
            if (bestCount < Math.Max(10, total / 4)) return false;
            r = (byte)(bestKey & 0xFF);
            g = (byte)((bestKey >> 8) & 0xFF);
            b = (byte)((bestKey >> 16) & 0xFF);
            return true;
        }
        finally
        {
            ReleaseDC(IntPtr.Zero, dc);
        }
    }

    /// <summary>Reads one physical screen pixel. Returns false when the pixel cannot be read.</summary>
    public static bool TryGetScreenPixel(int x, int y, out byte r, out byte g, out byte b)
    {
        r = g = b = 0;
        IntPtr dc = GetDC(IntPtr.Zero);
        if (dc == IntPtr.Zero) return false;
        try
        {
            uint color = GetPixel(dc, x, y);
            if (color == 0xFFFFFFFF) return false;
            r = (byte)(color & 0xFF);
            g = (byte)((color >> 8) & 0xFF);
            b = (byte)((color >> 16) & 0xFF);
            return true;
        }
        finally
        {
            ReleaseDC(IntPtr.Zero, dc);
        }
    }

    public static double GetScale(IntPtr hwnd)
    {
        uint dpi = GetDpiForWindow(hwnd);
        return dpi == 0 ? 1.0 : dpi / 96.0;
    }

    /// <summary>Moves a popup (for example a taskbar jump list) near a screen point, kept inside the work area.</summary>
    public static void MoveWindowTo(IntPtr hwnd, int x, int y, bool hideDuringMove = false)
    {
        if (hwnd == IntPtr.Zero || !GetWindowRect(hwnd, out RECT rect)) return;
        int w = rect.Width;
        int h = rect.Height;
        RECT work = GetMonitorWorkArea(hwnd);
        const int margin = 8;
        int minX = work.Left + margin;
        int maxX = Math.Max(minX, work.Right - margin - w);
        int minY = work.Top + margin;
        int maxY = Math.Max(minY, work.Bottom - margin - h);
        if (y > maxY) y = Math.Max(minY, y - h);
        x = Math.Clamp(x, minX, maxX);
        y = Math.Clamp(y, minY, maxY);
        if (hideDuringMove) ShowWindow(hwnd, SW_HIDE);
        SetWindowPos(hwnd, HWND_TOPMOST, x, y, 0, 0,
            SWP_NOSIZE | SWP_NOACTIVATE | (hideDuringMove ? SWP_SHOWWINDOW : 0));
    }

    public static RECT GetMonitorWorkArea(IntPtr hwnd)
    {
        IntPtr mon = MonitorFromWindow(hwnd, MONITOR_DEFAULTTONEAREST);
        var info = new MONITORINFO { cbSize = Marshal.SizeOf<MONITORINFO>() };
        if (mon != IntPtr.Zero && GetMonitorInfo(mon, ref info)) return info.rcWork;
        return new RECT { Left = 0, Top = 0, Right = 1920, Bottom = 1080 };
    }

    public static void HardenWindowChrome(IntPtr hwnd)
    {
        RemoveWindowBorder(hwnd);
        MakeBorderlessPopup(hwnd);
        RemoveWindowBorder(hwnd);
    }

    public static RECT GetMonitorBounds(IntPtr hwnd)
    {
        IntPtr mon = MonitorFromWindow(hwnd, MONITOR_DEFAULTTONEAREST);
        var info = new MONITORINFO { cbSize = Marshal.SizeOf<MONITORINFO>() };
        if (mon != IntPtr.Zero && GetMonitorInfo(mon, ref info)) return info.rcMonitor;
        return new RECT { Left = 0, Top = 0, Right = 1920, Bottom = 1080 };
    }

    // ---- Shell icons, names and activation -------------------------------------------------

    public const uint SHGFI_ICON = 0x000000100;
    public const uint SHGFI_LARGEICON = 0x000000000;
    public const uint SHGFI_PIDL = 0x000000008;
    public const uint SHGFI_DISPLAYNAME = 0x000000200;
    public const uint SHGFI_SYSICONINDEX = 0x000004000;
    public const uint SHGFI_ICONLOCATION = 0x000001000;

    public const int SHIL_LARGE = 0;
    public const int SHIL_SMALL = 1;
    public const int SHIL_EXTRALARGE = 2;
    public const int SHIL_JUMBO = 4;
    public const int ILD_TRANSPARENT = 0x00000001;

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    public struct SHFILEINFO
    {
        public IntPtr hIcon;
        public int iIcon;
        public uint dwAttributes;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 260)] public string szDisplayName;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 80)] public string szTypeName;
    }

    [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
    public static extern IntPtr SHGetFileInfo(string path, uint fileAttributes, ref SHFILEINFO info, uint infoSize, uint flags);

    [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
    public static extern IntPtr SHGetFileInfo(IntPtr pidl, uint fileAttributes, ref SHFILEINFO info, uint infoSize, uint flags);

    [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
    public static extern int SHParseDisplayName(string name, IntPtr bindContext, out IntPtr pidl, uint sfgaoIn, out uint sfgaoOut);

    [DllImport("shell32.dll")]
    public static extern void ILFree(IntPtr pidl);

    [DllImport("shell32.dll")]
    public static extern int SHGetImageList(int imageList, ref Guid riid, [MarshalAs(UnmanagedType.Interface)] out IImageList? imageListOut);

    [DllImport("user32.dll")]
    public static extern bool DestroyIcon(IntPtr hIcon);

    [DllImport("user32.dll", EntryPoint = "PrivateExtractIconsW", CharSet = CharSet.Unicode, ExactSpelling = true, SetLastError = true)]
    private static extern uint PrivateExtractIcons(string fileName, int iconIndex, int cxIcon, int cyIcon,
        [Out] IntPtr[] icons, [Out] uint[]? iconIds, uint iconCount, uint flags);

    /// <summary>Extracts one icon at the requested pixel size from an .ico, .exe, or .dll file.</summary>
    public static IntPtr ExtractIconAtSize(string fileName, int iconIndex, int sizePx)
    {
        var icons = new IntPtr[1];
        uint count = PrivateExtractIcons(fileName, iconIndex, sizePx, sizePx, icons, null, 1, 0);
        return count == 1 && icons[0] != IntPtr.Zero ? icons[0] : IntPtr.Zero;
    }

    public static readonly Guid IID_IImageList = new("46EB5926-582E-4017-9FDF-E8998DAA0950");

    [ComImport, Guid("46EB5926-582E-4017-9FDF-E8998DAA0950"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    public interface IImageList
    {
        void Add();
        void ReplaceIcon();
        void SetOverlayImage();
        void Replace();
        void AddMasked();
        void Draw();
        void Remove();
        [PreserveSig] int GetIcon(int index, int flags, out IntPtr hIcon);
    }

    /// <summary>Gets a HICON of one specific shell image-list size from an image index. Caller destroys it.</summary>
    public static IntPtr GetIconFromImageListIndex(int imageIndex, int shil)
    {
        if (imageIndex < 0) return IntPtr.Zero;
        Guid iid = IID_IImageList;
        IImageList? list = null;
        try
        {
            if (SHGetImageList(shil, ref iid, out list) != 0 || list is null) return IntPtr.Zero;
            if (list.GetIcon(imageIndex, ILD_TRANSPARENT, out IntPtr hIcon) == 0) return hIcon;
            return IntPtr.Zero;
        }
        catch
        {
            return IntPtr.Zero;
        }
        finally
        {
            if (list is not null) Marshal.ReleaseComObject(list);
        }
    }

    /// <summary>Gets a 256px (or 48px fallback) HICON from a shell image-list index. Caller destroys it.</summary>
    public static IntPtr GetIconFromImageListIndex(int imageIndex)
    {
        foreach (int size in new[] { SHIL_JUMBO, SHIL_EXTRALARGE })
        {
            IntPtr hIcon = GetIconFromImageListIndex(imageIndex, size);
            if (hIcon != IntPtr.Zero) return hIcon;
        }
        return IntPtr.Zero;
    }

    [ComImport, Guid("2e941141-7f97-4756-ba1d-9decde894a3d"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    public interface IApplicationActivationManager
    {
        [PreserveSig] int ActivateApplication(
            [MarshalAs(UnmanagedType.LPWStr)] string appUserModelId,
            [MarshalAs(UnmanagedType.LPWStr)] string? arguments,
            int options,
            out uint processId);
        void ActivateForFile();
        void ActivateForProtocol();
    }

    [ComImport, Guid("45BA127D-10A8-46EA-8AB7-56EA9078943C")]
    public class ApplicationActivationManager
    {
    }

    // ---- Raw UI Automation COM (only the few slots we need) --------------------------------

    public const int UIA_TreeScope_Descendants = 4;
    public const int UIA_BoundingRectanglePropertyId = 30001;
    public const int UIA_ControlTypePropertyId = 30003;
    public const int UIA_NamePropertyId = 30005;
    public const int UIA_IsOffscreenPropertyId = 30010;
    public const int UIA_AutomationIdPropertyId = 30011;
    public const int UIA_ClassNamePropertyId = 30012;

    [ComImport, Guid("ff48dba4-60ef-4201-aa87-54103eef594e")]
    public class CUIAutomation
    {
    }

    [ComImport, Guid("352ffba8-0973-437c-a61f-f64cafd81df9"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    public interface IUIAutomationCondition
    {
    }

    [ComImport, Guid("30cbe57d-d9d0-452a-ab13-7ac5ac4825ee"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    public interface IUIAutomation
    {
        void CompareElements();
        void CompareRuntimeIds();
        void GetRootElement();
        IUIAutomationElement ElementFromHandle(IntPtr hwnd);
        void ElementFromPoint();
        void GetFocusedElement();
        void GetRootElementBuildCache();
        void ElementFromHandleBuildCache();
        void ElementFromPointBuildCache();
        void GetFocusedElementBuildCache();
        void CreateTreeWalker();
        void ControlViewWalker();
        void ContentViewWalker();
        void RawViewWalker();
        void RawViewCondition();
        void ControlViewCondition();
        void ContentViewCondition();
        void CreateCacheRequest();
        IUIAutomationCondition CreateTrueCondition();
    }

    [ComImport, Guid("d22108aa-8ac5-49a5-837b-37bbb3d7591e"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    public interface IUIAutomationElement
    {
        void SetFocus();
        void GetRuntimeId();
        void FindFirst();
        IUIAutomationElementArray FindAll(int scope, IUIAutomationCondition condition);
        void FindFirstBuildCache();
        void FindAllBuildCache();
        void BuildUpdatedCache();
        [return: MarshalAs(UnmanagedType.Struct)]
        object? GetCurrentPropertyValue(int propertyId);
    }

    [ComImport, Guid("14314595-b4bc-4055-95f2-58f2e42c9855"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    public interface IUIAutomationElementArray
    {
        int Length { get; }
        IUIAutomationElement GetElement(int index);
    }
}
