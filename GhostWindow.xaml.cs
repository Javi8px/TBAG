using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Media;
using Windows.Graphics;
using WinRT.Interop;

namespace TBAG;

/// <summary>A small click-through icon that follows the cursor while an item is dragged.</summary>
public sealed partial class GhostWindow : Window
{
    private bool _shown;

    public IntPtr Hwnd { get; }
    public new AppWindow AppWindow { get; }
    public double Scale { get; private set; } = 1.0;
    public const double SizeDip = 72;

    public GhostWindow(IconService icons)
    {
        InitializeComponent();
        Title = "TBAG drag";
        Hwnd = WindowNative.GetWindowHandle(this);
        AppWindow = AppWindow.GetFromWindowId(Microsoft.UI.Win32Interop.GetWindowIdFromWindow(Hwnd));
        var presenter = (OverlappedPresenter)AppWindow.Presenter;
        presenter.SetBorderAndTitleBar(false, false);
        presenter.IsResizable = false;
        presenter.IsMaximizable = false;
        presenter.IsMinimizable = false;
        presenter.IsAlwaysOnTop = true;
        AppWindow.IsShownInSwitchers = false;
        Native.AddExStyle(Hwnd, Native.WS_EX_TOOLWINDOW | Native.WS_EX_TRANSPARENT | Native.WS_EX_NOACTIVATE);
        Native.HardenWindowChrome(Hwnd);
        Scale = Native.GetScale(Hwnd);
        if (Scale <= 0) Scale = 1.0;
        int px = (int)Math.Round(SizeDip * Scale);
        AppWindow.MoveAndResize(new RectInt32(0, 0, px, px));
        _ = icons;
    }

    public void SetIcon(FrameworkElement icon, IconService icons)
    {
        IconHost.Children.Clear();
        IconHost.Children.Add(icon);
    }

    public void ShowAtCursor(int cursorX, int cursorY)
    {
        int px = (int)Math.Round(SizeDip * Scale);
        int x = cursorX - px / 2;
        int y = cursorY - px / 2;
        AppWindow.MoveAndResize(new RectInt32(x, y, px, px));
        if (!_shown)
        {
            AppWindow.Show(false);
            _shown = true;
        }
        Native.SetWindowPos(Hwnd, Native.HWND_TOPMOST, 0, 0, 0, 0,
            Native.SWP_NOMOVE | Native.SWP_NOSIZE | Native.SWP_NOACTIVATE | Native.SWP_SHOWWINDOW);
    }

    public void HideGhost()
    {
        if (_shown) Native.ShowWindow(Hwnd, 0);
    }
}
