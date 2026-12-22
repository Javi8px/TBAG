using Microsoft.UI.Dispatching;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Windows.Graphics;
using WinRT.Interop;

namespace TBAG;

/// <summary>Taskbar-style hover preview with live DWM thumbnails of an app's open windows.</summary>
public sealed partial class PreviewWindow : Window
{
    private const double Pad = 8;
    private const double Gap = 8;
    private const double ThumbWidth = 180;
    private const double ThumbHeight = 110;
    private const double HeaderHeight = 30;
    private const double RegionGap = 4;
    private const double CaptionHeight = 22;

    private readonly List<IntPtr> _thumbnails = new();
    private bool _shown;
    private readonly DispatcherQueueTimer _hoverTimer;
    private IntPtr _hoverHwnd;
    private IntPtr _peekHwnd;
    private IntPtr _peekPrevAbove;
    private bool _peekWasIconic;

    public IntPtr Hwnd { get; }
    public new AppWindow AppWindow { get; }
    public double Scale { get; private set; } = 1.0;
    public Native.RECT WindowRectPx { get; private set; }
    public bool IsShown => _shown && Native.IsWindowVisible(Hwnd);
    public Action<IntPtr>? WindowChosen { get; set; }
    public Action? WindowClosed { get; set; }

    public PreviewWindow()
    {
        InitializeComponent();
        Title = "TBAG preview";
        Hwnd = WindowNative.GetWindowHandle(this);
        AppWindow = AppWindow.GetFromWindowId(Microsoft.UI.Win32Interop.GetWindowIdFromWindow(Hwnd));
        var presenter = (OverlappedPresenter)AppWindow.Presenter;
        presenter.SetBorderAndTitleBar(false, false);
        presenter.IsResizable = false;
        presenter.IsMaximizable = false;
        presenter.IsMinimizable = false;
        presenter.IsAlwaysOnTop = true;
        AppWindow.IsShownInSwitchers = false;
        Native.AddExStyle(Hwnd, Native.WS_EX_TOOLWINDOW | Native.WS_EX_NOACTIVATE);
        Native.HardenWindowChrome(Hwnd);
        Scale = Native.GetScale(Hwnd);
        if (Scale <= 0) Scale = 1.0;

        _hoverTimer = DispatcherQueue.GetForCurrentThread().CreateTimer();
        _hoverTimer.Interval = TimeSpan.FromMilliseconds(350);
        _hoverTimer.IsRepeating = false;
        _hoverTimer.Tick += (_, _) =>
        {
            _hoverTimer.Stop();
            IntPtr hwnd = _hoverHwnd;
            _hoverHwnd = IntPtr.Zero;
            if (hwnd != IntPtr.Zero && Native.IsWindow(hwnd))
            {
                // Show the window on screen for now, but do not activate it.
                EndPeek();
                _peekHwnd = hwnd;
                (_peekPrevAbove, _peekWasIconic) = AppLauncher.PeekWindow(hwnd);
            }
        };
    }

    public void ShowForApp(AppInfo app, IReadOnlyList<AppWindowInfo> windows, Native.RECT anchor, Native.RECT taskbarRect)
    {
        int count = Math.Min(windows.Count, 3);
        if (count == 0)
        {
            HidePreview();
            return;
        }

        ClearThumbnails();
        Stack.Children.Clear();

        double widthDip = Pad * 2 + count * ThumbWidth + (count - 1) * Gap;
        double heightDip = Pad * 2 + HeaderHeight + Gap + ThumbHeight + RegionGap + CaptionHeight;
        Root.Width = widthDip;
        Root.Height = heightDip;

        Button MakeCloseButton(AppWindowInfo window, double size, double glyphSize)
        {
            // Windows 11 taskbar preview close button: red rounded square with a white X.
            var red = new SolidColorBrush(Windows.UI.Color.FromArgb(0xFF, 0xC4, 0x2B, 0x1C));
            var redHover = new SolidColorBrush(Windows.UI.Color.FromArgb(0xFF, 0xE8, 0x11, 0x23));
            var redPressed = new SolidColorBrush(Windows.UI.Color.FromArgb(0xFF, 0xA6, 0x24, 0x17));
            var clear = new SolidColorBrush(Windows.UI.Color.FromArgb(0, 0, 0, 0));
            var white = new SolidColorBrush(Windows.UI.Color.FromArgb(0xFF, 0xFF, 0xFF, 0xFF));
            var button = new Button
            {
                Width = size,
                Height = size,
                MinWidth = 0,
                MinHeight = 0,
                Padding = new Thickness(0),
                CornerRadius = new CornerRadius(4),
                BorderThickness = new Thickness(0),
                Background = red,
                Foreground = white,
                HorizontalAlignment = HorizontalAlignment.Right,
                VerticalAlignment = VerticalAlignment.Center,
                Content = new FontIcon
                {
                    Glyph = "\uE711",
                    FontSize = glyphSize,
                    Foreground = white,
                },
            };
            button.Resources["ButtonBackground"] = red;
            button.Resources["ButtonBackgroundPointerOver"] = redHover;
            button.Resources["ButtonBackgroundPressed"] = redPressed;
            button.Resources["ButtonBackgroundDisabled"] = red;
            button.Resources["ButtonForeground"] = white;
            button.Resources["ButtonForegroundPointerOver"] = white;
            button.Resources["ButtonForegroundPressed"] = white;
            button.Resources["ButtonBorderBrush"] = clear;
            button.Resources["ButtonBorderBrushPointerOver"] = clear;
            button.Resources["ButtonBorderBrushPressed"] = clear;
            ToolTipService.SetToolTip(button, Strings.T("preview_close"));
            AutomationProperties.SetName(button, Strings.T("preview_close"));
            button.Click += (_, _) =>
            {
                _hoverTimer.Stop();
                _hoverHwnd = IntPtr.Zero;
                _peekHwnd = IntPtr.Zero;
                _peekPrevAbove = IntPtr.Zero;
                _peekWasIconic = false;
                if (Native.IsWindow(window.Hwnd))
                {
                    Native.PostMessage(window.Hwnd, Native.WM_CLOSE, IntPtr.Zero, IntPtr.Zero);
                    Log.Info($"Closed window '{window.Title}' from the taskbar preview.");
                }
                WindowClosed?.Invoke();
            };
            return button;
        }

        var header = new Grid { Height = HeaderHeight };
        header.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        header.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        var title = new TextBlock
        {
            Text = app.Name,
            FontSize = 13,
            FontWeight = Microsoft.UI.Text.FontWeights.SemiBold,
            Foreground = new SolidColorBrush(Windows.UI.Color.FromArgb(0xF2, 0xFF, 0xFF, 0xFF)),
            TextTrimming = TextTrimming.CharacterEllipsis,
            TextWrapping = TextWrapping.NoWrap,
            MaxLines = 1,
            Height = HeaderHeight,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(0, 0, 6, 0),
        };
        Grid.SetColumn(title, 0);
        header.Children.Add(title);
        if (count == 1)
        {
            var headerClose = MakeCloseButton(windows[0], 26, 11);
            Grid.SetColumn(headerClose, 1);
            header.Children.Add(headerClose);
        }
        Stack.Children.Add(header);

        var row = new StackPanel { Orientation = Orientation.Horizontal, Spacing = Gap };
        Stack.Children.Add(row);

        double cellTopDip = Pad + HeaderHeight + Gap;
        int wPx = (int)Math.Round(widthDip * Scale);
        int hPx = (int)Math.Round(heightDip * Scale);
        var monitor = Native.GetMonitorWorkArea(Hwnd);
        int margin = (int)Math.Round(6 * Scale);
        int centerX = anchor.Left + anchor.Width / 2;
        int x = Math.Clamp(centerX - wPx / 2, monitor.Left + margin, Math.Max(monitor.Left + margin, monitor.Right - wPx - margin));
        int y = Math.Max(monitor.Top + margin, taskbarRect.Top - hPx - (int)Math.Round(8 * Scale));

        WindowRectPx = new Native.RECT { Left = x, Top = y, Right = x + wPx, Bottom = y + hPx };
        AppWindow.MoveAndResize(new RectInt32(x, y, wPx, hPx));
        if (!_shown)
        {
            AppWindow.Show(false);
            _shown = true;
        }
        Native.SetWindowPos(Hwnd, Native.HWND_TOPMOST, 0, 0, 0, 0,
            Native.SWP_NOMOVE | Native.SWP_NOSIZE | Native.SWP_NOACTIVATE | Native.SWP_SHOWWINDOW);

        for (int i = 0; i < count; i++)
        {
            var window = windows[i];
            var cell = new Grid { Width = ThumbWidth, RowSpacing = RegionGap };
            cell.RowDefinitions.Add(new RowDefinition { Height = new GridLength(ThumbHeight) });
            cell.RowDefinitions.Add(new RowDefinition { Height = new GridLength(CaptionHeight) });

            var thumbArea = new Grid { Width = ThumbWidth, Height = ThumbHeight };
            var thumbBorder = new Border
            {
                Width = ThumbWidth,
                Height = ThumbHeight,
                CornerRadius = new CornerRadius(4),
                Background = new SolidColorBrush(Windows.UI.Color.FromArgb(0xFF, 0x11, 0x11, 0x11)),
            };
            thumbArea.Children.Add(thumbBorder);
            Grid.SetRow(thumbArea, 0);
            cell.Children.Add(thumbArea);

            // The live DWM picture is drawn over the preview's own buttons. A single window gets
            // the Windows-style close button in the header; with several windows each caption
            // row gets its own red close button below the picture.
            Button? closeButton = count > 1 ? MakeCloseButton(window, 20, 9) : null;

            var captionRow = new Grid();
            captionRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            captionRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            var captionText = new TextBlock
            {
                Text = window.Title,
                FontSize = 11,
                Foreground = new SolidColorBrush(Windows.UI.Color.FromArgb(0xE6, 0xFF, 0xFF, 0xFF)),
                TextTrimming = TextTrimming.CharacterEllipsis,
                TextWrapping = TextWrapping.NoWrap,
                MaxLines = 1,
                Height = CaptionHeight,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 0, 4, 0),
            };
            Grid.SetColumn(captionText, 0);
            captionRow.Children.Add(captionText);
            if (closeButton is not null)
            {
                Grid.SetColumn(closeButton, 1);
                captionRow.Children.Add(closeButton);
            }

            var caption = new Border
            {
                Height = CaptionHeight,
                Background = new SolidColorBrush(Windows.UI.Color.FromArgb(0, 0, 0, 0)),
                Child = captionRow,
            };
            Grid.SetRow(caption, 1);
            cell.Children.Add(caption);

            bool PressIsOnCloseButton(object? source)
            {
                if (closeButton is null) return false;
                var node = source as DependencyObject;
                while (node is not null && !ReferenceEquals(node, closeButton))
                {
                    node = VisualTreeHelper.GetParent(node);
                }
                return node is not null;
            }

            void OpenWindow()
            {
                // A click opens the window permanently; do not undo the peek.
                _hoverTimer.Stop();
                _hoverHwnd = IntPtr.Zero;
                _peekHwnd = IntPtr.Zero;
                _peekPrevAbove = IntPtr.Zero;
                _peekWasIconic = false;
                WindowChosen?.Invoke(window.Hwnd);
            }
            thumbBorder.PointerPressed += (_, e) =>
            {
                if (!e.GetCurrentPoint(thumbBorder).Properties.IsLeftButtonPressed) return;
                e.Handled = true;
                OpenWindow();
            };
            caption.PointerPressed += (_, e) =>
            {
                if (!e.GetCurrentPoint(caption).Properties.IsLeftButtonPressed) return;
                if (PressIsOnCloseButton(e.OriginalSource)) return;
                e.Handled = true;
                OpenWindow();
            };
            // Hovering a thumbnail opens that window, like moving off the taskbar button.
            thumbBorder.PointerEntered += (_, _) =>
            {
                _hoverHwnd = window.Hwnd;
                _hoverTimer.Stop();
                _hoverTimer.Start();
            };
            thumbBorder.PointerExited += (_, _) =>
            {
                _hoverTimer.Stop();
                _hoverHwnd = IntPtr.Zero;
                EndPeek();
            };

            row.Children.Add(cell);

            double cellLeftDip = Pad + i * (ThumbWidth + Gap);
            RegisterThumbnail(window.Hwnd, cellLeftDip, cellTopDip);
        }
    }

    private void RegisterThumbnail(IntPtr source, double leftDip, double topDip)
    {
        try
        {
            if (Native.DwmRegisterThumbnail(Hwnd, source, out IntPtr thumb) != 0 || thumb == IntPtr.Zero) return;
            _thumbnails.Add(thumb);

            int destLeft = (int)Math.Round(leftDip * Scale);
            int destTop = (int)Math.Round(topDip * Scale);
            int destWidth = (int)Math.Round(ThumbWidth * Scale);
            int destHeight = (int)Math.Round(ThumbHeight * Scale);

            int fitLeft = destLeft;
            int fitTop = destTop;
            int fitWidth = destWidth;
            int fitHeight = destHeight;
            if (Native.DwmQueryThumbnailSourceSize(thumb, out var sourceSize) == 0 && sourceSize.cx > 0 && sourceSize.cy > 0)
            {
                double ratio = Math.Min((double)destWidth / sourceSize.cx, (double)destHeight / sourceSize.cy);
                fitWidth = Math.Max(1, (int)Math.Round(sourceSize.cx * ratio));
                fitHeight = Math.Max(1, (int)Math.Round(sourceSize.cy * ratio));
                fitLeft = destLeft + (destWidth - fitWidth) / 2;
                fitTop = destTop + (destHeight - fitHeight) / 2;
            }

            var props = new Native.DWM_THUMBNAIL_PROPERTIES
            {
                dwFlags = Native.DWM_TNP_RECTDESTINATION | Native.DWM_TNP_VISIBLE | Native.DWM_TNP_OPACITY | Native.DWM_TNP_SOURCECLIENTAREAONLY,
                rcDestination = new Native.RECT { Left = fitLeft, Top = fitTop, Right = fitLeft + fitWidth, Bottom = fitTop + fitHeight },
                opacity = 255,
                fVisible = true,
                fSourceClientAreaOnly = true,
            };
            Native.DwmUpdateThumbnailProperties(thumb, ref props);
        }
        catch
        {
            // A preview is optional; do not break the strip if DWM refuses a window.
        }
    }

    private void ClearThumbnails()
    {
        foreach (IntPtr thumb in _thumbnails)
        {
            try { Native.DwmUnregisterThumbnail(thumb); } catch { }
        }
        _thumbnails.Clear();
    }

    private void EndPeek()
    {
        if (_peekHwnd == IntPtr.Zero) return;
        AppLauncher.EndPeek(_peekHwnd, _peekPrevAbove, _peekWasIconic);
        _peekHwnd = IntPtr.Zero;
        _peekPrevAbove = IntPtr.Zero;
        _peekWasIconic = false;
    }

    public void HidePreview()
    {
        EndPeek();
        if (!_shown) return;
        ClearThumbnails();
        Native.ShowWindow(Hwnd, 0);
    }
}
