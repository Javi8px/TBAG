using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Windows.Graphics;
using Windows.UI;
using WinRT.Interop;

namespace TBAG;

public sealed partial class DockWindow : Window
{
    private readonly List<TileVisual> _tiles = new();
    private bool _shown;

    public TbagController? Controller { get; set; }
    public IntPtr Hwnd { get; private set; }
    public new AppWindow AppWindow { get; private set; } = null!;
    public double Scale { get; private set; } = 1.0;
    public Native.RECT WindowRectPx { get; private set; }
    public IReadOnlyList<TileVisual> Tiles => _tiles;

    public DockWindow()
    {
        InitializeComponent();
        Title = "TBAG";
        Hwnd = WindowNative.GetWindowHandle(this);
        AppWindow = AppWindow.GetFromWindowId(Microsoft.UI.Win32Interop.GetWindowIdFromWindow(Hwnd));
        var presenter = (OverlappedPresenter)AppWindow.Presenter;
        presenter.SetBorderAndTitleBar(false, false);
        presenter.IsResizable = false;
        presenter.IsMaximizable = false;
        presenter.IsMinimizable = false;
        presenter.IsAlwaysOnTop = true;
        AppWindow.IsShownInSwitchers = false;
        Native.MakeToolWindow(Hwnd);
        Native.HardenWindowChrome(Hwnd);
    }

    public void SetDock(IReadOnlyList<TileVisual> tiles, Native.RECT dockRectPx, Color backgroundColor)
    {
        _tiles.Clear();
        _tiles.AddRange(tiles);
        ItemsHost.Children.Clear();
        foreach (var tile in _tiles)
        {
            ItemsHost.Children.Add(tile.Root);
            tile.Root.PointerPressed += OnTilePointerPressed;
            tile.Root.PointerEntered += OnTilePointerEntered;
            tile.Root.PointerExited += OnTilePointerExited;
            tile.Root.RightTapped += OnTileRightTapped;
        }

        Scale = Native.GetScale(Hwnd);
        if (Scale <= 0) Scale = 1.0;

        double widthDip = dockRectPx.Width / Scale;
        double heightDip = dockRectPx.Height / Scale;
        Root.Width = widthDip;
        Root.Height = heightDip;
        Root.Background = new SolidColorBrush(backgroundColor);

        WindowRectPx = dockRectPx;
        UpdateTopBorder();
        AppWindow.MoveAndResize(new RectInt32(dockRectPx.Left, dockRectPx.Top, dockRectPx.Width, dockRectPx.Height));
        if (!_shown)
        {
            AppWindow.Show(false);
            _shown = true;
        }
        else
        {
            Native.ShowWindow(Hwnd, Native.SW_SHOWNOACTIVATE);
        }
        Native.SetWindowPos(Hwnd, Native.HWND_TOPMOST, 0, 0, 0, 0,
            Native.SWP_NOMOVE | Native.SWP_NOSIZE | Native.SWP_NOACTIVATE | Native.SWP_SHOWWINDOW);
        Native.EnsureDockOwnedByTaskbar(Hwnd);
    }

    public void SetBackground(Color color)
    {
        Root.Background = new SolidColorBrush(color);
        UpdateTopBorder();
    }

    /// <summary>Copies the thin taskbar edge line color above the strip, and follows theme changes.</summary>
    private void UpdateTopBorder()
    {
        if (WindowRectPx.Width <= 0) return;
        bool light = ThemeManager.IsSystemLightTheme();
        Color? edge = Native.GetScreenPixel(WindowRectPx.Left - 2, WindowRectPx.Top);
        if (edge is Color c)
        {
            double lum = (0.299 * c.R + 0.587 * c.G + 0.114 * c.B) / 255.0;
            // Reject a sample from the other theme, for example in the middle of a theme switch.
            if ((light && lum < 0.45) || (!light && lum > 0.6)) edge = null;
        }
        Color border = edge ?? (light
            ? Color.FromArgb(255, 0xD9, 0xD9, 0xD9)
            : Color.FromArgb(255, 0x40, 0x40, 0x40));
        TopBorder.Background = new SolidColorBrush(border);
    }

    public void HideDock()
    {
        if (!_shown) return;
        Native.ShowWindow(Hwnd, 0);
    }

    public void ShowDock()
    {
        if (!_shown) return;
        Native.ShowWindow(Hwnd, Native.SW_SHOWNOACTIVATE);
        Native.SetWindowPos(Hwnd, Native.HWND_TOPMOST, 0, 0, 0, 0,
            Native.SWP_NOMOVE | Native.SWP_NOSIZE | Native.SWP_NOACTIVATE | Native.SWP_SHOWWINDOW);
    }

    public Native.RECT GetCellScreenRect(int index)
    {
        double scale = Scale <= 0 ? 1.0 : Scale;
        double cellHeight = Ui.DockItemHeight * scale;
        int x = WindowRectPx.Left + (int)Math.Round(index * Ui.DockItemWidth * scale);
        int y = WindowRectPx.Top + (int)Math.Round((WindowRectPx.Height - cellHeight) / 2.0);
        return new Native.RECT
        {
            Left = x,
            Top = y,
            Right = x + (int)Math.Round(Ui.DockItemWidth * scale),
            Bottom = y + (int)Math.Round(cellHeight),
        };
    }

    /// <summary>Returns true if the topmost style had to be restored.</summary>
    public bool EnsureTopmost()
    {
        if (!_shown) return false;
        Native.EnsureDockOwnedByTaskbar(Hwnd);
        UpdateTopBorder();
        return Native.EnsureTopmost(Hwnd);
    }

    public Native.RECT CellScreenRectFor(int index) => GetCellScreenRect(index);

    /// <summary>Shows or hides the drop insertion line at a position in DIPs from the left of the strip.</summary>
    public void ShowInsertLine(bool visible, double xDip = 0)
    {
        InsertLine.Visibility = visible ? Visibility.Visible : Visibility.Collapsed;
        if (visible) InsertLine.Margin = new Thickness(Math.Max(0, xDip - InsertLine.Width / 2), 0, 0, 0);
    }

    public Native.RECT GetTileScreenRect(TileVisual tile)
    {
        int index = _tiles.IndexOf(tile);
        return index < 0 ? default : GetCellScreenRect(index);
    }

    private void OnTilePointerPressed(object sender, PointerRoutedEventArgs e)
    {
        if (sender is not FrameworkElement element) return;
        var tile = _tiles.FirstOrDefault(t => ReferenceEquals(t.Root, element));
        if (tile is null) return;
        var point = e.GetCurrentPoint(null);
        if (!point.Properties.IsLeftButtonPressed) return;
        Controller?.BeginPress(tile, null);
        e.Handled = true;
    }

    private void OnTilePointerEntered(object sender, PointerRoutedEventArgs e)
    {
        if (sender is FrameworkElement element)
        {
            var tile = _tiles.FirstOrDefault(t => ReferenceEquals(t.Root, element));
            if (tile is not null) Controller?.OnTilePointerEntered(tile, null);
        }
    }

    private void OnTilePointerExited(object sender, PointerRoutedEventArgs e)
    {
        if (sender is FrameworkElement element)
        {
            var tile = _tiles.FirstOrDefault(t => ReferenceEquals(t.Root, element));
            if (tile is not null) Controller?.OnTilePointerExited(tile, null);
        }
    }

    private void OnTileRightTapped(object sender, RightTappedRoutedEventArgs e)
    {
        if (sender is not FrameworkElement element) return;
        var tile = _tiles.FirstOrDefault(t => ReferenceEquals(t.Root, element));
        if (tile is null) return;
        Controller?.ShowContextMenu(tile, null, element, e.GetPosition(element));
        e.Handled = true;
    }
}
