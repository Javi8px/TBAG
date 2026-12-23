using System.Diagnostics;
using System.Numerics;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Shapes;
using XamlPath = Microsoft.UI.Xaml.Shapes.Path;
using Windows.Foundation;
using Windows.Graphics;
using Windows.UI;
using WinRT.Interop;

namespace TBAG;

/// <summary>A rounded-square popup that holds one group's icons and its editable name.</summary>
public sealed partial class GroupWindow : Window
{
    private readonly List<TileVisual> _tiles = new();
    private TbagNode? _group;
    private TextBlock? _titleText;
    private TextBox? _titleBox;
    private Button? _addButton;
    private Border? _hoverLabelBorder;
    private TextBlock? _hoverLabelText;
    private bool _editingTitle;
    private bool _shown;
    private DispatcherQueueTimer? _slideTimer;
    private readonly Stopwatch _slideWatch = new();
    private int _slideX;
    private int _slideFromY;
    private int _slideToY;
    private const double SlideDurationMs = 190;
    private const double SlideOffsetDip = 22;

    public TbagController? Controller { get; set; }
    public IntPtr Hwnd { get; private set; }
    public new AppWindow AppWindow { get; private set; } = null!;
    public double Scale { get; private set; } = 1.0;
    public double PanelWidthDip { get; private set; } = Ui.PanelMinSize;
    public double PanelHeightDip { get; private set; } = Ui.PanelMinSize;
    public double OriginXDip { get; private set; }
    public double OriginYDip { get; private set; }
    public double CellWidthDip { get; private set; } = Ui.PanelCell;
    public double CellHeightDip { get; private set; } = Ui.PanelCell;
    public int Columns { get; private set; } = 3;
    public int Rows { get; private set; } = 2;
    public bool NeedsScroll { get; private set; }
    public Native.RECT WindowRectPx { get; private set; }
    public Native.RECT CardRectPx { get; private set; }
    public IReadOnlyList<TileVisual> Tiles => _tiles;
    public bool IsTitleEditing => _editingTitle;

    public GroupWindow()
    {
        InitializeComponent();
        Title = "TBAG group";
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

        // A soft shadow in the transparent margin around the rounded card.
        Card.Shadow = new ThemeShadow();
        Card.Translation = new Vector3(0, 0, 16);
        Closed += (_, _) => _slideTimer?.Stop();
    }

    public void SetContent(IReadOnlyList<TileVisual> tiles, Ui.PanelLayout layout, TbagNode group)
    {
        _group = group;
        _editingTitle = false;
        _tiles.Clear();
        _tiles.AddRange(tiles);
        foreach (var tile in _tiles) tile.Root.PointerPressed += OnTilePointerPressed;

        PanelWidthDip = layout.Width;
        PanelHeightDip = layout.Height;
        OriginXDip = layout.OriginX;
        OriginYDip = layout.OriginY;
        CellWidthDip = layout.CellWidth;
        CellHeightDip = layout.CellHeight;
        Columns = layout.Columns;
        Rows = layout.Rows;
        NeedsScroll = layout.NeedsScroll;

        Scale = Native.GetScale(Hwnd);
        if (Scale <= 0) Scale = 1.0;

        var grid = new Grid
        {
            Width = layout.ContentWidth,
            Height = layout.ContentHeight,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = layout.NeedsScroll ? VerticalAlignment.Top : VerticalAlignment.Center,
        };
        for (int c = 0; c < layout.Columns; c++)
        {
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(layout.CellWidth) });
        }
        for (int r = 0; r < layout.Rows; r++)
        {
            grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(layout.CellHeight) });
        }
        for (int i = 0; i < _tiles.Count; i++)
        {
            var tile = _tiles[i];
            tile.Root.Width = layout.CellWidth;
            tile.Root.Height = layout.CellHeight;
            Grid.SetRow(tile.Root, i / layout.Columns);
            Grid.SetColumn(tile.Root, i % layout.Columns);
            grid.Children.Add(tile.Root);
        }

        var layoutRoot = new Grid
        {
            Width = layout.Width,
            Height = layout.Height,
        };
        layoutRoot.RowDefinitions.Add(new RowDefinition { Height = new GridLength(Ui.PanelPadding) });
        layoutRoot.RowDefinitions.Add(new RowDefinition { Height = new GridLength(Ui.PanelHeaderHeight) });
        layoutRoot.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        layoutRoot.RowDefinitions.Add(new RowDefinition { Height = new GridLength(Ui.PanelPadding) });

        var titleBrush = Ui.Brush(Color.FromArgb(0xFF, 0xF2, 0xF2, 0xF2));
        // Keep the centered title clear of the small + button in the top-right corner.
        double titleInset = Ui.PanelPadding + 20;

        _titleText = new TextBlock
        {
            Text = group.Name,
            FontSize = Ui.PanelTitleFontSize,
            FontWeight = Microsoft.UI.Text.FontWeights.SemiBold,
            Foreground = titleBrush,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            TextAlignment = TextAlignment.Center,
            TextTrimming = TextTrimming.CharacterEllipsis,
            TextWrapping = TextWrapping.NoWrap,
            MaxLines = 1,
            Margin = new Thickness(titleInset, 0, titleInset, 0),
            Padding = new Thickness(6, 2, 6, 2),
        };
        ToolTipService.SetToolTip(_titleText, Strings.T("click_to_rename"));
        _titleText.Tapped += OnTitleTapped;
        Grid.SetRow(_titleText, 1);
        layoutRoot.Children.Add(_titleText);

        _titleBox = new TextBox
        {
            Text = group.Name,
            FontSize = Ui.PanelTitleFontSize,
            FontWeight = Microsoft.UI.Text.FontWeights.SemiBold,
            Foreground = titleBrush,
            Background = Ui.Brush(Color.FromArgb(0, 0, 0, 0)),
            BorderBrush = Ui.Brush(Color.FromArgb(0, 0, 0, 0)),
            BorderThickness = new Thickness(0),
            CornerRadius = new CornerRadius(0),
            Padding = new Thickness(4, 0, 4, 0),
            Margin = new Thickness(titleInset, 0, titleInset, 0),
            MinHeight = 0,
            Height = 26,
            HorizontalAlignment = HorizontalAlignment.Stretch,
            VerticalAlignment = VerticalAlignment.Center,
            TextAlignment = TextAlignment.Center,
            MaxLength = 32,
            IsSpellCheckEnabled = false,
            Visibility = Visibility.Collapsed,
        };
        _titleBox.KeyDown += OnTitleKeyDown;
        _titleBox.LostFocus += OnTitleLostFocus;
        Grid.SetRow(_titleBox, 1);
        layoutRoot.Children.Add(_titleBox);

        // Small + button in the top-right corner opens the file picker. It is not part of the icon grid.
        _addButton = new Button
        {
            Width = 26,
            Height = 26,
            MinWidth = 0,
            MinHeight = 0,
            CornerRadius = new CornerRadius(13),
            Padding = new Thickness(0),
            HorizontalAlignment = HorizontalAlignment.Right,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(0, 0, 10, 0),
            Background = Ui.Brush(Color.FromArgb(0, 0, 0, 0)),
            BorderThickness = new Thickness(0),
            Content = CreatePlusGlyph(),
        };
        ToolTipService.SetToolTip(_addButton, Strings.T("add_files"));
        AutomationProperties.SetName(_addButton, Strings.T("add_files"));
        _addButton.Click += (_, _) =>
        {
            if (_group is not null) Controller?.AddFilesToGroup(_group);
        };
        Grid.SetRow(_addButton, 1);
        layoutRoot.Children.Add(_addButton);

        FrameworkElement body;
        if (layout.NeedsScroll)
        {
            body = new ScrollViewer
            {
                Width = layout.Width - 2 * Ui.PanelPadding,
                Height = layout.Height - 2 * Ui.PanelPadding - Ui.PanelHeaderHeight,
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
                VerticalAlignment = VerticalAlignment.Center,
                HorizontalAlignment = HorizontalAlignment.Center,
                Content = grid,
            };
        }
        else
        {
            body = grid;
        }
        Grid.SetRow(body, 2);
        layoutRoot.Children.Add(body);

        // Small hover label drawn inside the panel window above an app tile when Labels are off.
        // It is not a separate popup window, so it never steals the pointer or causes a busy cursor.
        _hoverLabelText = new TextBlock
        {
            FontSize = 12,
            FontWeight = Microsoft.UI.Text.FontWeights.SemiBold,
            MaxWidth = 220,
            TextTrimming = TextTrimming.CharacterEllipsis,
            TextWrapping = TextWrapping.NoWrap,
            MaxLines = 1,
        };
        _hoverLabelBorder = new Border
        {
            Background = Ui.Brush(Color.FromArgb(0xF2, 0x2B, 0x2B, 0x2B)),
            BorderBrush = Ui.Brush(Color.FromArgb(0x33, 0xFF, 0xFF, 0xFF)),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(5),
            Padding = new Thickness(7, 3, 7, 3),
            IsHitTestVisible = false,
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Top,
            Visibility = Visibility.Collapsed,
            Child = _hoverLabelText,
        };
        // Span every row so the label can sit anywhere over the panel, not only in the top padding row.
        Grid.SetRow(_hoverLabelBorder, 0);
        Grid.SetRowSpan(_hoverLabelBorder, 4);
        layoutRoot.Children.Add(_hoverLabelBorder);

        ContentHost.Children.Clear();
        ContentHost.Children.Add(layoutRoot);

        Card.Width = layout.Width;
        Card.Height = layout.Height;
        DropRing.Width = layout.Width;
        DropRing.Height = layout.Height;
        Title = $"TBAG - {group.Name}";
    }

    /// <summary>A crisp vector plus with rounded ends (sharp at every DPI).</summary>
    private static XamlPath CreatePlusGlyph()
    {
        var horizontal = new PathFigure { StartPoint = new Point(1.5, 5.5), IsClosed = false };
        horizontal.Segments.Add(new LineSegment { Point = new Point(9.5, 5.5) });
        var vertical = new PathFigure { StartPoint = new Point(5.5, 1.5), IsClosed = false };
        vertical.Segments.Add(new LineSegment { Point = new Point(5.5, 9.5) });
        var geometry = new PathGeometry();
        geometry.Figures.Add(horizontal);
        geometry.Figures.Add(vertical);
        return new XamlPath
        {
            Data = geometry,
            Width = 11,
            Height = 11,
            Stroke = Ui.Brush(Color.FromArgb(0xE6, 0xFF, 0xFF, 0xFF)),
            StrokeThickness = 1.5,
            StrokeStartLineCap = PenLineCap.Round,
            StrokeEndLineCap = PenLineCap.Round,
            StrokeLineJoin = PenLineJoin.Round,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
        };
    }

    public void SetDropHighlight(bool on)
    {
        DropRing.Visibility = on ? Visibility.Visible : Visibility.Collapsed;
    }

    /// <summary>Shows the app name just above its tile inside the open group panel.</summary>
    public void ShowHoverLabel(TileVisual tile, string text)
    {
        if (_hoverLabelText is null || _hoverLabelBorder is null) return;
        int index = _tiles.IndexOf(tile);
        if (index < 0) return;
        int col = index % Math.Max(1, Columns);
        int row = index / Math.Max(1, Columns);
        double tileCenterX = Ui.PanelShadowMargin + 1 + OriginXDip + col * CellWidthDip + CellWidthDip / 2.0;
        double tileTop = Ui.PanelShadowMargin + 1 + OriginYDip + row * CellHeightDip;
        double outerWidth = PanelWidthDip + 2 * Ui.PanelShadowMargin;
        double labelWidth = Math.Min(236, Math.Max(36, text.Length * 6.8 + 18));
        double left = Math.Clamp(tileCenterX - labelWidth / 2.0, 4, Math.Max(4, outerWidth - labelWidth - 4));
        _hoverLabelText.Text = text;
        _hoverLabelBorder.Margin = new Thickness(left, Math.Max(2, tileTop - 26), 0, 0);
        _hoverLabelBorder.Visibility = Visibility.Visible;
    }

    public void HideHoverLabel()
    {
        if (_hoverLabelBorder is not null) _hoverLabelBorder.Visibility = Visibility.Collapsed;
    }

    public void ApplyTheme(PanelTheme theme, bool squareCorners, bool noPanelBorder = false)
    {
        Card.Background = Ui.Brush(theme.Background);
        Card.BorderBrush = Ui.Brush(theme.Border);
        Card.BorderThickness = new Thickness(noPanelBorder ? 0 : 1);
        DropRing.BorderBrush = Ui.Brush(theme.DropRing);
        var corners = new CornerRadius(squareCorners ? 0 : 12);
        Card.CornerRadius = corners;
        DropRing.CornerRadius = corners;
        if (_titleText is not null) _titleText.Foreground = Ui.Brush(theme.Foreground);
        if (_titleBox is not null)
        {
            _titleBox.Foreground = Ui.Brush(theme.Foreground);
            _titleBox.Background = Ui.Brush(Color.FromArgb(0, 0, 0, 0));
            _titleBox.BorderBrush = Ui.Brush(Color.FromArgb(0, 0, 0, 0));
            _titleBox.BorderThickness = new Thickness(0);
        }
        if (_addButton is not null)
        {
            _addButton.Background = Ui.Brush(Color.FromArgb(0, 0, 0, 0));
            _addButton.BorderBrush = Ui.Brush(theme.AddForeground);
            if (_addButton.Content is Shape glyph) glyph.Stroke = Ui.Brush(theme.AddForeground);
        }
        if (_hoverLabelBorder is not null)
        {
            _hoverLabelBorder.Background = Ui.Brush(theme.IsLight
                ? Color.FromArgb(0xF2, 0xF3, 0xF3, 0xF3)
                : Color.FromArgb(0xF2, 0x2B, 0x2B, 0x2B));
            _hoverLabelBorder.BorderBrush = Ui.Brush(theme.Border);
        }
        if (_hoverLabelText is not null) _hoverLabelText.Foreground = Ui.Brush(theme.Foreground);
        foreach (var tile in _tiles) tile.ApplyTheme(theme);
    }

    public void RefreshTitle(string name)
    {
        if (_titleText is not null) _titleText.Text = name;
        if (_titleBox is not null) _titleBox.Text = name;
        Title = $"TBAG - {name}";
    }

    public void ShowAt(int windowX, int windowY, bool slideFromTop = false)
    {
        double scale = Scale <= 0 ? 1.0 : Scale;
        int outerWidth = (int)Math.Round((PanelWidthDip + 2 * Ui.PanelShadowMargin) * scale);
        int outerHeight = (int)Math.Round((PanelHeightDip + 2 * Ui.PanelShadowMargin) * scale);
        int margin = (int)Math.Round(Ui.PanelShadowMargin * scale);

        // Keep the rects at the final place while the window slides, so a child panel
        // placed right after this one never lands on a moving parent rect.
        UpdateRects(windowX, windowY, outerWidth, outerHeight, margin);

        int offset = (int)Math.Round(SlideOffsetDip * scale);
        int startY = _shown ? windowY : windowY + (slideFromTop ? -offset : offset);

        AppWindow.MoveAndResize(new RectInt32(windowX, startY, outerWidth, outerHeight));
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

        // Slide to the final position. Root panels come from below, child panels from above
        // so they never slide over the panel below them.
        _slideX = windowX;
        _slideFromY = startY;
        _slideToY = windowY;
        if (startY == windowY)
        {
            _slideTimer?.Stop();
            return;
        }
        if (_slideTimer is null)
        {
            _slideTimer = DispatcherQueue.GetForCurrentThread().CreateTimer();
            _slideTimer.Interval = TimeSpan.FromMilliseconds(15);
            _slideTimer.IsRepeating = true;
            _slideTimer.Tick += (_, _) => OnSlideTick();
        }
        _slideWatch.Restart();
        _slideTimer.Start();
    }

    private void OnSlideTick()
    {
        double t = Math.Clamp(_slideWatch.Elapsed.TotalMilliseconds / SlideDurationMs, 0, 1);
        double ease = 1 - Math.Pow(1 - t, 3);
        int y = _slideFromY + (int)Math.Round((_slideToY - _slideFromY) * ease);
        Native.SetWindowPos(Hwnd, Native.HWND_TOPMOST, _slideX, y, 0, 0,
            Native.SWP_NOSIZE | Native.SWP_NOACTIVATE);
        if (t >= 1)
        {
            _slideTimer?.Stop();
            _slideWatch.Stop();
        }
    }

    private void UpdateRects(int windowX, int windowY, int outerWidth, int outerHeight, int margin)
    {
        WindowRectPx = new Native.RECT
        {
            Left = windowX,
            Top = windowY,
            Right = windowX + outerWidth,
            Bottom = windowY + outerHeight,
        };
        CardRectPx = new Native.RECT
        {
            Left = windowX + margin,
            Top = windowY + margin,
            Right = windowX + outerWidth - margin,
            Bottom = windowY + outerHeight - margin,
        };
    }

    /// <summary>Returns true if the topmost style had to be restored.</summary>
    public bool EnsureTopmost() => _shown && Native.EnsureTopmost(Hwnd);

    public Native.RECT GetCellScreenRect(int index)
    {
        if (index < 0 || index >= _tiles.Count) return default;
        int row = index / Columns;
        int col = index % Columns;
        double scale = Scale <= 0 ? 1.0 : Scale;
        int cardX = CardRectPx.Left;
        int cardY = CardRectPx.Top;

        // Border thickness is 1 DIP; the inner content shifts by that amount.
        int x = cardX + (int)Math.Round((1 + OriginXDip + col * CellWidthDip) * scale);
        int y = cardY + (int)Math.Round((1 + OriginYDip + row * CellHeightDip) * scale);
        return new Native.RECT
        {
            Left = x,
            Top = y,
            Right = x + (int)Math.Round(CellWidthDip * scale),
            Bottom = y + (int)Math.Round(CellHeightDip * scale),
        };
    }

    private void OnTilePointerPressed(object sender, PointerRoutedEventArgs e)
    {
        if (sender is not FrameworkElement element) return;
        var tile = _tiles.FirstOrDefault(t => ReferenceEquals(t.Root, element));
        if (tile is null) return;
        var point = e.GetCurrentPoint(null);
        if (!point.Properties.IsLeftButtonPressed) return;
        Controller?.BeginPress(tile, Controller.FindPanel(this));
        e.Handled = true;
    }

    private void OnTitleTapped(object sender, TappedRoutedEventArgs e)
    {
        if (_group is null || _editingTitle) return;
        BeginTitleEdit();
        e.Handled = true;
    }

    private void BeginTitleEdit()
    {
        if (_titleBox is null || _titleText is null || _group is null) return;
        _editingTitle = true;
        _titleBox.Text = _group.Name;
        _titleText.Visibility = Visibility.Collapsed;
        _titleBox.Visibility = Visibility.Visible;

        // The panel normally never takes focus, so activate it before typing.
        Activate();
        DispatcherQueue.TryEnqueue(() =>
        {
            if (!_editingTitle || _titleBox is null) return;
            _titleBox.Focus(FocusState.Programmatic);
            _titleBox.SelectionStart = _titleBox.Text.Length;
            _titleBox.SelectionLength = 0;
        });
    }

    private void OnTitleKeyDown(object sender, KeyRoutedEventArgs e)
    {
        if (e.Key == Windows.System.VirtualKey.Enter)
        {
            CommitTitle();
            e.Handled = true;
        }
        else if (e.Key == Windows.System.VirtualKey.Escape)
        {
            CancelTitle();
            e.Handled = true;
        }
    }

    private void OnTitleLostFocus(object sender, RoutedEventArgs e)
    {
        if (_editingTitle) CommitTitle();
    }

    private void CommitTitle()
    {
        if (!_editingTitle || _titleBox is null || _titleText is null) return;
        _editingTitle = false;

        string oldName = _group?.Name ?? "";
        string name = _titleBox.Text.Trim();
        if (name.Length == 0) name = oldName;

        _titleBox.Text = name;
        _titleBox.Visibility = Visibility.Collapsed;
        _titleText.Text = name;
        _titleText.Visibility = Visibility.Visible;
        Title = $"TBAG - {name}";

        if (_group is not null && name != oldName)
        {
            Controller?.RenameGroup(_group, name);
        }
    }

    private void CancelTitle()
    {
        if (!_editingTitle || _titleBox is null || _titleText is null) return;
        _editingTitle = false;
        string name = _group?.Name ?? "";
        _titleBox.Text = name;
        _titleBox.Visibility = Visibility.Collapsed;
        _titleText.Text = name;
        _titleText.Visibility = Visibility.Visible;
    }
}
