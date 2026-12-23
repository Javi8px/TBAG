using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Windows.Foundation;
using Windows.UI;

namespace TBAG;

/// <summary>
/// Owns the taskbar strip, the open group panels, drag-to-group, persistence and the scan loop.
/// Everything here runs on the UI thread, except TaskbarService.Scan and icon extraction.
/// </summary>
public sealed class TbagController
{
    private readonly record struct DropTarget(TileVisual? Tile, PanelState? Panel, int InsertIndex = -1);

    public sealed class PanelState
    {
        public required TbagNode Group { get; init; }
        public required GroupWindow Window { get; init; }
        public PanelState? Parent { get; set; }
        public TbagNode? AnchorNode { get; set; }
        public List<TileVisual> Tiles { get; set; } = new();
        public PanelState? Child { get; set; }
    }

    private readonly TbagStore _store = new();
    private readonly TbagState _state;
    private readonly TbagSettings _settings;
    private readonly IconService _icons;
    private readonly DockWindow _dock;
    private readonly GhostWindow _ghost;
    private readonly PreviewWindow _preview;
    private readonly DispatcherQueueTimer _previewTimer;
    private TileVisual? _previewTile;
    private PanelState? _previewPanel;
    private DateTime? _previewHideAt;
    private TrayIcon? _tray;
    private readonly DispatcherQueue _dispatcher;
    private readonly DispatcherQueueTimer _tickTimer;
    private readonly DispatcherQueueTimer _hoverTimer;

    private TaskbarScanResult? _scan;
    private bool _scanning;
    private int _tickCount;
    private bool _started;
    private bool _appliedLabels;
    private bool _appliedSquareCorners;
    private bool _appliedNoPanelBorder;

    private readonly List<TileVisual> _dockTiles = new();
    private PanelState? _rootPanel;
    private readonly List<PanelState> _panels = new(); // root panel first, deepest last
    private DateTime? _outsideSince;
    private DateTime _panelHoldUntil;
    private bool _menuOpen;
    private IntPtr _nativeMenuHwnd;
    private int _pendingJumpListX;
    private int _pendingJumpListY;
    private DateTime _pendingJumpListUntil;
    private Native.POINT _jumpListMoveTo;
    private bool _hasJumpListMoveTo;
    private bool _pickerOpen;
    private Color _taskbarColor = ThemeManager.DefaultTaskbarColor;
    private Color? _systemTrayColor;
    private PanelTheme _currentTheme;
    public event Action? ThemeChanged;
    public event Action? SystemThemeChanged;
    private bool _lastSystemLight;
    private SettingsWindow? _settingsWindow;

    private TileVisual? _hoverTile;
    private PanelState? _hoverPanel;

    private TileVisual? _pressTile;
    private PanelState? _pressPanel;
    private Native.POINT _pressCursor;
    private bool _dragging;
    private DropTarget? _dropTarget;

    private bool _pendingRefresh;
    private List<string>? _pendingChain;

    private bool IsTitleEditing() => _panels.Any(p => p.Window.IsTitleEditing);
    private bool IsUiBusy => _pressTile is not null || _menuOpen || _pickerOpen || IsTitleEditing();

    public TbagController()
    {
        _dispatcher = DispatcherQueue.GetForCurrentThread();
        _state = _store.Load();
        _settings = _store.LoadSettings();
        _appliedLabels = _settings.ShowLabels;
        _appliedSquareCorners = _settings.SquareCorners;
        _appliedNoPanelBorder = _settings.NoPanelBorder;
        _lastSystemLight = ThemeManager.IsSystemLightTheme();
        _currentTheme = ThemeManager.Resolve(_settings, _taskbarColor, _lastSystemLight, _taskbarColor);
        _icons = new IconService(_store.IconCacheDirectory);
        _dock = new DockWindow { Controller = this };
        _ghost = new GhostWindow(_icons);
        _preview = new PreviewWindow { WindowChosen = OnPreviewWindowChosen, WindowClosed = HideDockPreview };

        _previewTimer = _dispatcher.CreateTimer();
        _previewTimer.Interval = TimeSpan.FromMilliseconds(450);
        _previewTimer.IsRepeating = false;
        _previewTimer.Tick += (_, _) => OnPreviewTimer();

        _hoverTimer = _dispatcher.CreateTimer();
        _hoverTimer.Interval = TimeSpan.FromMilliseconds(280);
        _hoverTimer.IsRepeating = false;
        _hoverTimer.Tick += (_, _) => OnHoverTimer();

        _tickTimer = _dispatcher.CreateTimer();
        _tickTimer.Interval = TimeSpan.FromMilliseconds(30);
        _tickTimer.IsRepeating = true;
        _tickTimer.Tick += (_, _) => OnTick();
    }

    public void Start()
    {
        if (_started) return;
        _started = true;
        Log.Initialize(_store.LogPath);
        string[] args = Environment.GetCommandLineArgs().Skip(1).ToArray();
        Log.Info(args.Length == 0 ? "TBAG started." : $"TBAG started with arguments: {string.Join(' ', args)}.");
        _tray = new TrayIcon(ShowSettings, ExitTbag);
        _tickTimer.Start();
        _ = ScanOnceAsync();
    }

    // ---- Scanning and dock refresh ---------------------------------------------------------

    private async Task ScanOnceAsync()
    {
        if (_scanning) return;
        _scanning = true;
        try
        {
            var watch = System.Diagnostics.Stopwatch.StartNew();
            TaskbarScanResult result = await Task.Run(TaskbarService.Scan);
            watch.Stop();
            if (watch.ElapsedMilliseconds > 400)
            {
                Log.Info($"Taskbar scan took {watch.ElapsedMilliseconds} ms.");
            }
            if (!result.Success) return;

            TaskbarScanResult? old = _scan;
            bool first = old is null;
            bool structuralChanged = first || old!.StructuralSignature != result.StructuralSignature;
            bool visualChanged = !first && old!.VisualSignature != result.VisualSignature;
            _scan = result;
            _taskbarColor = SampleDockColor(result);
            _dock.SetBackground(_taskbarColor);
            RefreshAppearance();

            bool treeChanged = TbagStore.Reconcile(_state, result.Apps);
            if (first)
            {
                Log.Info($"Taskbar scan found {result.Apps.Count} apps: " +
                         string.Join(", ", result.Apps.Select(a => a.Name)));
            }

            if (first || treeChanged || structuralChanged)
            {
                if (treeChanged || first) _store.Save(_state);
                RequestRefresh(CurrentChainIds());
            }
            else if (visualChanged)
            {
                // Only running dots changed. Leave open popups alone; refresh the strip when idle.
                if (!IsUiBusy)
                {
                    RefreshDock();
                }
                else
                {
                    _pendingRefresh = true;
                    _pendingChain ??= CurrentChainIds();
                }
            }
        }
        catch (Exception ex)
        {
            Log.Error("Taskbar scan loop failed.", ex);
        }
        finally
        {
            _scanning = false;
        }
    }

    private void RequestRefresh(List<string> chainIds)
    {
        if (IsUiBusy)
        {
            _pendingRefresh = true;
            _pendingChain ??= chainIds;
            return;
        }
        ApplyRefresh(chainIds);
    }

    private void ApplyRefresh(List<string>? chainIds)
    {
        _pendingRefresh = false;
        _pendingChain = null;
        RefreshDock();
        RestoreChain(chainIds ?? CurrentChainIds());
    }

    private List<string> CurrentChainIds()
    {
        if (_rootPanel is null) return new List<string>();
        var chain = new List<string>();
        foreach (var p in _panels) chain.Add(p.Group.Id);
        return chain;
    }

    private void RestoreChain(List<string> ids)
    {
        ClosePanels();
        PanelState? parent = null;
        foreach (string id in ids)
        {
            var group = _state.Root.FindNode(id);
            if (group is null || group.Kind != NodeKind.Group) break;
            if (parent is null)
            {
                if (!_state.Root.Children.Contains(group)) break;
                parent = CreatePanel(group, null, group);
            }
            else
            {
                if (!parent.Group.Children.Contains(group)) break;
                parent = CreatePanel(group, parent, group);
            }
        }
    }

    private void RefreshDock()
    {
        if (_scan is null) return;
        HideDockPreview();

        _dockTiles.Clear();
        double uiScale = UiScale();
        foreach (var node in _state.Root.Children)
        {
            _dockTiles.Add(ItemVisualFactory.Create(node, Ui.DockItemWidth, Ui.DockItemHeight, Ui.DockIconSize, 4, _icons, isDock: true, uiScale));
        }

        var rect = new Native.RECT
        {
            Left = _scan.FirstButtonLeft,
            Top = _scan.TaskbarRect.Top,
            Right = _scan.LastButtonRight,
            Bottom = _scan.TaskbarRect.Bottom,
        };
        if (rect.Right <= rect.Left)
        {
            rect.Right = rect.Left + (int)Math.Ceiling(Math.Max(1, _dockTiles.Count) * Ui.DockItemWidth * _dock.Scale);
        }
        Color dockColor = SampleDockColor(_scan);
        _taskbarColor = dockColor;
        _dock.SetDock(_dockTiles, rect, dockColor);
        foreach (var tile in _dockTiles) ApplyTileToolTip(tile, isDock: true);
        RefreshAppearance();
    }

    private void ApplyHoverSetting()
    {
        if (!_settings.HoverOpensGroups)
        {
            _hoverTimer.Stop();
            _hoverTile = null;
            _hoverPanel = null;
        }
        foreach (var tile in _dockTiles) ApplyTileToolTip(tile, isDock: true);
        foreach (var panel in _panels)
        {
            foreach (var tile in panel.Tiles) ApplyTileToolTip(tile, isDock: false);
        }
    }

    private void ApplyTileToolTip(TileVisual tile, bool isDock)
    {
        if (tile.Node.Kind == NodeKind.Group)
        {
            if (isDock)
            {
                // Show the group name on the taskbar even when hovering opens the group.
                ToolTipService.SetToolTip(tile.Root, tile.Node.Name);
                ToolTipService.SetPlacement(tile.Root, PlacementMode.Top);
            }
            else
            {
                // Names under icons or the in-panel hover label handle group tiles inside panels.
                ToolTipService.SetToolTip(tile.Root, null);
            }
            return;
        }

        ToolTipService.SetToolTip(tile.Root, null);
    }

    private void RefreshAppearance()
    {
        bool systemLight = _settings.PanelTheme == PanelThemeMode.System && ThemeManager.IsSystemLightTheme();
        Color systemTrayColor = _systemTrayColor ?? _taskbarColor;
        var theme = ThemeManager.Resolve(_settings, _taskbarColor, systemLight, systemTrayColor);
        bool themeChanged = _currentTheme != theme;
        bool cornersChanged = _appliedSquareCorners != _settings.SquareCorners
            || _appliedNoPanelBorder != _settings.NoPanelBorder;
        _appliedSquareCorners = _settings.SquareCorners;
        _appliedNoPanelBorder = _settings.NoPanelBorder;
        if (!themeChanged && !cornersChanged) return;
        if (themeChanged)
        {
            _currentTheme = theme;
            ThemeChanged?.Invoke();
        }
        foreach (var panel in _panels)
        {
            panel.Window.ApplyTheme(theme, _settings.SquareCorners, _settings.NoPanelBorder);
        }
    }

    private static Color SampleDockColor(TaskbarScanResult scan)
    {
        // Match the real taskbar background: sample a gap beside the app buttons.
        int leftGap = scan.FirstButtonLeft - scan.TaskbarRect.Left;
        int rightGap = scan.TaskbarRect.Right - scan.LastButtonRight;
        int x;
        if (leftGap > 100) x = scan.TaskbarRect.Left + 24;
        else if (rightGap > 100) x = scan.LastButtonRight + 24;
        else x = scan.TaskbarRect.Left + 4;
        int y = scan.TaskbarRect.Top + scan.TaskbarRect.Height / 2;

        if (Native.TryGetScreenPixel(x, y, out byte r, out byte g, out byte b))
        {
            return Color.FromArgb(255, r, g, b);
        }
        return Color.FromArgb(255, 28, 28, 28);
    }

    // ---- Panels ----------------------------------------------------------------------------

    private void ClosePanels()
    {
        if (_previewPanel is not null) HideDockPreview();
        _hoverTimer.Stop();
        _hoverTile = null;
        _hoverPanel = null;
        for (int i = _panels.Count - 1; i >= 0; i--)
        {
            try
            {
                _panels[i].Window.Close();
            }
            catch
            {
                // The window may already be closing.
            }
        }
        _panels.Clear();
        _rootPanel = null;
        _outsideSince = null;
    }

    private void ClosePanelBranch(PanelState panel)
    {
        for (var p = _previewPanel; p is not null; p = p.Parent)
        {
            if (ReferenceEquals(p, panel)) { HideDockPreview(); break; }
        }
        if (panel.Child is not null)
        {
            ClosePanelBranch(panel.Child);
            panel.Child = null;
        }
        try
        {
            panel.Window.Close();
        }
        catch
        {
            // The window may already be closing.
        }
        _panels.Remove(panel);
    }

    private List<TileVisual> CreatePanelTiles(TbagNode group, PanelState panel, Ui.PanelLayout layout)
    {
        var tiles = new List<TileVisual>();
        double uiScale = UiScale();
        foreach (var child in group.Children)
        {
            var tile = ItemVisualFactory.Create(child, layout.CellWidth, layout.CellHeight, layout.IconSize, 4, _icons,
                isDock: false, uiScale, showLabel: _settings.ShowLabels);
            var capturedTile = tile;
            var capturedPanel = panel;
            tile.Root.PointerEntered += (_, _) =>
            {
                OnTilePointerEntered(capturedTile, capturedPanel);
                if (!_settings.ShowLabels)
                {
                    capturedPanel.Window.ShowHoverLabel(capturedTile, capturedTile.Node.Name);
                }
            };
            tile.Root.PointerExited += (_, _) =>
            {
                OnTilePointerExited(capturedTile, capturedPanel);
                capturedPanel.Window.HideHoverLabel();
            };
            tile.Root.RightTapped += (_, e) =>
            {
                ShowContextMenu(capturedTile, capturedPanel, capturedTile.Root, e.GetPosition(capturedTile.Root));
                e.Handled = true;
            };
            tiles.Add(tile);
        }
        return tiles;
    }

    private PanelState CreatePanel(TbagNode group, PanelState? parent, TbagNode anchor)
    {
        var window = new GroupWindow { Controller = this };
        var panel = new PanelState
        {
            Group = group,
            Window = window,
            Parent = parent,
            AnchorNode = anchor,
        };
        var layout = Ui.ComputePanelLayout(group.Children.Count, _settings.ShowLabels);
        panel.Tiles = CreatePanelTiles(group, panel, layout);
        window.SetContent(panel.Tiles, layout, group);
        window.ApplyTheme(_currentTheme, _settings.SquareCorners, _settings.NoPanelBorder);
        foreach (var tile in panel.Tiles) ApplyTileToolTip(tile, isDock: false);
        PositionPanel(panel);
        _panels.Add(panel);
        if (parent is null) _rootPanel = panel;
        else parent.Child = panel;
        return panel;
    }

    private void PositionPanel(PanelState panel)
    {
        var window = panel.Window;
        double scale = window.Scale <= 0 ? 1.0 : window.Scale;
        int margin = (int)Math.Round(Ui.PanelShadowMargin * scale);
        int cardW = (int)Math.Round(window.PanelWidthDip * scale);
        int cardH = (int)Math.Round(window.PanelHeightDip * scale);
        int gap = (int)Math.Round(8 * scale);
        int workPad = (int)Math.Round(8 * scale);

        Native.RECT work = Native.GetMonitorWorkArea(_dock.Hwnd);
        if (_scan is not null)
        {
            // The overlay lives on the taskbar's monitor; use that monitor's work area.
            var monitorInfo = new Native.MONITORINFO { cbSize = System.Runtime.InteropServices.Marshal.SizeOf<Native.MONITORINFO>() };
            IntPtr mon = Native.MonitorFromWindow(_dock.Hwnd, Native.MONITOR_DEFAULTTONEAREST);
            if (mon != IntPtr.Zero && Native.GetMonitorInfo(mon, ref monitorInfo)) work = monitorInfo.rcWork;
        }

        Native.RECT anchorRect = panel.Parent is null
            ? GetDockTileRect(panel.AnchorNode)
            : panel.Parent.Window.GetCellScreenRect(panel.Parent.Tiles.FindIndex(t => ReferenceEquals(t.Node, panel.AnchorNode)));

        if (anchorRect.Right <= anchorRect.Left)
        {
            // Fallback: center over the taskbar strip.
            anchorRect = _dock.WindowRectPx;
        }

        int anchorCx = anchorRect.Left + anchorRect.Width / 2;
        int anchorCy = anchorRect.Top + anchorRect.Height / 2;
        int cardX, cardY;

        if (panel.Parent is null)
        {
            bool taskbarAtBottom = _scan is null || (_scan.TaskbarRect.Top + _scan.TaskbarRect.Height / 2) > (work.Top + work.Bottom) / 2;
            cardX = anchorCx - cardW / 2;
            cardY = taskbarAtBottom
                ? _dock.WindowRectPx.Top - gap - cardH
                : _dock.WindowRectPx.Bottom + gap;
            cardX = Math.Clamp(cardX, work.Left + workPad, Math.Max(work.Left + workPad, work.Right - workPad - cardW));
            cardY = Math.Clamp(cardY, work.Top + workPad, Math.Max(work.Top + workPad, work.Bottom - workPad - cardH));
        }
        else
        {
            var ancestors = new List<Native.RECT>();
            for (var p = panel.Parent; p is not null; p = p.Parent) ancestors.Add(p.Window.CardRectPx);
            Native.RECT parentCard = panel.Parent.Window.CardRectPx;

            // Place the child centred above the parent panel so the chain lines up.
            // Fall back to centred below, then beside the parent when there is no room.
            int parentCenterX = parentCard.Left + parentCard.Width / 2;
            (int X, int Y)[] candidates =
            {
                (parentCenterX - cardW / 2, parentCard.Top - gap - cardH),      // above the parent, centred
                (parentCenterX - cardW / 2, parentCard.Bottom + gap),           // below the parent, centred
                (parentCard.Right + gap, parentCard.Top),                       // right of the parent, top-aligned
                (parentCard.Left - gap - cardW, parentCard.Top),                // left of the parent, top-aligned
            };

            long bestScore = long.MaxValue;
            (int X, int Y) best = candidates[0];
            foreach (var candidate in candidates)
            {
                int x = Math.Clamp(candidate.X, work.Left + workPad, Math.Max(work.Left + workPad, work.Right - workPad - cardW));
                int y = Math.Clamp(candidate.Y, work.Top + workPad, Math.Max(work.Top + workPad, work.Bottom - workPad - cardH));
                var rect = new Native.RECT { Left = x, Top = y, Right = x + cardW, Bottom = y + cardH };
                long score = 0;
                if (rect.Left != candidate.X || rect.Top != candidate.Y) score += 10_000_000L;
                foreach (var anc in ancestors) score += OverlapArea(rect, anc) * 100L;
                if (score < bestScore)
                {
                    bestScore = score;
                    best = (x, y);
                }
                if (score == 0) break;
            }
            cardX = best.X;
            cardY = best.Y;
        }

        window.ShowAt(cardX - margin, cardY - margin, slideFromTop: panel.Parent is not null);
    }

    private static long OverlapArea(Native.RECT a, Native.RECT b)
    {
        int w = Math.Min(a.Right, b.Right) - Math.Max(a.Left, b.Left);
        int h = Math.Min(a.Bottom, b.Bottom) - Math.Max(a.Top, b.Top);
        return w > 0 && h > 0 ? (long)w * h : 0;
    }

    /// <summary>Current UI scale of the monitor the taskbar strip is on.</summary>
    private double UiScale()
    {
        double scale = Native.GetScale(_dock.Hwnd);
        return scale > 0 ? scale : 1.0;
    }

    private Native.RECT GetDockTileRect(TbagNode? node)
    {
        if (node is null) return default;
        int index = _dockTiles.FindIndex(t => ReferenceEquals(t.Node, node));
        return index < 0 ? default : _dock.CellScreenRectFor(index);
    }

    private Native.RECT GetTileScreenRect(TileVisual tile, PanelState? panel)
    {
        if (panel is null) return _dock.GetTileScreenRect(tile);
        int index = panel.Tiles.IndexOf(tile);
        return index < 0 ? default : panel.Window.GetCellScreenRect(index);
    }

    private bool IsTileValid(TileVisual? tile, PanelState? panel)
    {
        if (tile is null) return false;
        if (panel is null) return _dockTiles.Contains(tile) && _state.Root.Children.Contains(tile.Node);
        return _panels.Contains(panel) && panel.Tiles.Contains(tile) && panel.Group.Children.Contains(tile.Node);
    }

    internal PanelState? FindPanel(GroupWindow window)
        => _panels.FirstOrDefault(p => ReferenceEquals(p.Window, window));

    // ---- Hover / click / drag --------------------------------------------------------------

    public void OnTilePointerEntered(TileVisual tile, PanelState? panel)
    {
        if (tile.Node.Kind == NodeKind.App)
        {
            _previewTimer.Stop();
            _previewTile = tile;
            _previewPanel = panel;
            _previewHideAt = null;
            _previewTimer.Start();
            return;
        }
        if (tile.Node.Kind != NodeKind.Group) return;
        if (!_settings.HoverOpensGroups) return;
        if (panel is not null && !_panels.Contains(panel)) return;
        _hoverTile = tile;
        _hoverPanel = panel;
        _hoverTimer.Stop();
        _hoverTimer.Start();
    }

    public void OnTilePointerExited(TileVisual tile, PanelState? panel)
    {
        if (ReferenceEquals(_previewTile, tile))
        {
            if (_preview.IsShown)
            {
                // Keep the preview open briefly so the pointer can move onto it and click it.
                _previewHideAt = DateTime.UtcNow.AddMilliseconds(350);
            }
            else
            {
                HideDockPreview();
            }
        }
        if (ReferenceEquals(_hoverTile, tile) && ReferenceEquals(_hoverPanel, panel))
        {
            _hoverTimer.Stop();
            _hoverTile = null;
            _hoverPanel = null;
        }
    }

    private void HideDockPreview()
    {
        _previewTimer.Stop();
        _previewTile = null;
        _previewPanel = null;
        _previewHideAt = null;
        _preview.HidePreview();
    }

    private void OnPreviewWindowChosen(IntPtr hwnd)
    {
        HideDockPreview();
        if (AppLauncher.ActivateWindow(hwnd))
        {
            Log.Info("Activated a window from the taskbar preview.");
        }
    }

    private void UpdatePreviewVisibility()
    {
        if (!_preview.IsShown)
        {
            _previewHideAt = null;
            return;
        }
        var cursor = Native.CursorPosition();
        bool overPreview = Contains(_preview.WindowRectPx, cursor);
        bool overDockApp = false;
        if (!overPreview)
        {
            // Keep the preview while the pointer is on the tile that opened it, in the strip or a panel.
            overDockApp = _previewTile is not null && IsTileValid(_previewTile, _previewPanel)
                && Contains(GetTileScreenRect(_previewTile, _previewPanel), cursor);
        }
        if (!overPreview && !overDockApp)
        {
            foreach (var tile in _dockTiles)
            {
                if (tile.Node.Kind != NodeKind.App) continue;
                if (Contains(GetTileScreenRect(tile, null), cursor))
                {
                    overDockApp = true;
                    break;
                }
            }
        }
        if (overPreview || overDockApp)
        {
            _previewHideAt = null;
            return;
        }
        if (_previewHideAt is null)
        {
            _previewHideAt = DateTime.UtcNow.AddMilliseconds(350);
        }
        else if (DateTime.UtcNow >= _previewHideAt.Value)
        {
            HideDockPreview();
        }
    }

    private void OnPreviewTimer()
    {
        var tile = _previewTile;
        var panel = _previewPanel;
        if (tile is null || _dragging || IsUiBusy || _scan is null) return;
        if (!IsTileValid(tile, panel) || tile.Node.Kind != NodeKind.App || tile.Node.App is null) return;
        var rect = GetTileScreenRect(tile, panel);
        if (!Contains(rect, Native.CursorPosition())) return;
        var windows = AppLauncher.FindAppWindows(tile.Node.App, 3);
        if (windows.Count == 0) return;
        _previewHideAt = null;
        // The preview opens above the strip for strip tiles, or centred directly above the panel for panel tiles.
        if (panel is null)
        {
            _preview.ShowForApp(tile.Node.App, windows, rect, _scan.TaskbarRect);
        }
        else
        {
            var card = panel.Window.CardRectPx;
            _preview.ShowForApp(tile.Node.App, windows, card, card);
        }
    }

    private void OnHoverTimer()
    {
        var tile = _hoverTile;
        var panel = _hoverPanel;
        _hoverTile = null;
        _hoverPanel = null;
        if (tile is null || tile.Node.Kind != NodeKind.Group) return;
        if (!_settings.HoverOpensGroups) return;
        if (_dragging || IsUiBusy) return;
        if (panel is not null && !_panels.Contains(panel)) return;
        if (!IsTileValid(tile, panel)) return;

        var cursor = Native.CursorPosition();
        if (!Contains(GetTileScreenRect(tile, panel), cursor)) return;
        OpenFromTile(tile, panel);
    }

    private void OpenFromTile(TileVisual tile, PanelState? panel)
    {
        if (tile.Node.Kind != NodeKind.Group) return;

        if (panel is null)
        {
            if (!_dockTiles.Contains(tile)) return;
            if (_rootPanel is not null && ReferenceEquals(_rootPanel.AnchorNode, tile.Node)) return;
            ClosePanels();
            CreatePanel(tile.Node, null, tile.Node);
            return;
        }

        if (!_panels.Contains(panel) || !panel.Tiles.Contains(tile) || !panel.Group.Children.Contains(tile.Node)) return;
        if (panel.Child is not null && ReferenceEquals(panel.Child.AnchorNode, tile.Node)) return;
        if (panel.Child is not null)
        {
            ClosePanelBranch(panel.Child);
            panel.Child = null;
        }
        CreatePanel(tile.Node, panel, tile.Node);
    }

    private void HandleClick(TileVisual tile, PanelState? panel)
    {
        if (!IsTileValid(tile, panel)) return;
        if (tile.Node.Kind == NodeKind.App && tile.Node.App is not null)
        {
            var app = tile.Node.App;
            ClosePanels();
            AppLauncher.Invoke(app);
        }
        else if (tile.Node.Kind == NodeKind.Group)
        {
            OpenFromTile(tile, panel);
        }
    }

    public void BeginPress(TileVisual tile, PanelState? panel)
    {
        if (_pressTile is not null || !IsTileValid(tile, panel)) return;
        HideDockPreview();
        _pressTile = tile;
        _pressPanel = panel;
        _pressCursor = Native.CursorPosition();
        _dragging = false;
        _dropTarget = null;
        _hoverTimer.Stop();
        _hoverTile = null;
        _hoverPanel = null;
        Log.Info($"Press on {tile.Node.Name} at {_pressCursor.X},{_pressCursor.Y} (panel={panel is not null}).");
    }

    private void OnTick()
    {
        _tickCount++;
        CheckNativeMenu();
        if (_pressTile is not null) UpdatePress();

        if (_tickCount % 2 == 0)
        {
            UpdatePreviewVisibility();
        }

        if (_tickCount % 5 == 0)
        {
            UpdateOutside();
            if (_pendingRefresh && !IsUiBusy)
            {
                ApplyRefresh(_pendingChain);
            }
        }

        // Windows occasionally drops the topmost bit (activation changes, shell z-order changes).
        // Without it the real taskbar would cover the strip and receive its clicks.
        if (_tickCount % 32 == 0) EnsureOnTop();

        // Follow the hidden-icons overflow panel colour when it is open.
        if (_tickCount % 20 == 0) UpdateSystemTrayColor();

        // Follow a Windows light/dark theme switch even while the Settings window is open.
        if (_tickCount % 4 == 0) CheckSystemTheme();

        // The real taskbar repaints a moment after the theme flips; sample its colour again
        // for about a second so the strip catches up at once.
        if (_themeProbeUntil != default)
        {
            if (DateTime.UtcNow >= _themeProbeUntil) _themeProbeUntil = default;
            else if (_tickCount % 6 == 0) ResampleTaskbarColor();
        }

        if (!_scanning && !IsUiBusy && !Native.IsShellSurfaceActive())
        {
            // The scan uses cross-process UI Automation. Keep it infrequent and skip it while the
            // Start menu or tray flyout is open so Explorer stays responsive.
            int period = _scan is null ? 40 : 100; // retry quickly before the first scan, then every ~3s
            if (_tickCount % period == 0) _ = ScanOnceAsync();
        }
    }

    private void CheckSystemTheme()
    {
        bool light = ThemeManager.IsSystemLightTheme();
        if (light == _lastSystemLight) return;
        _lastSystemLight = light;
        Log.Info($"Windows theme changed to {(light ? "light" : "dark")}.");
        if (_scan is not null)
        {
            Color dockColor = SampleDockColor(_scan);
            _taskbarColor = dockColor;
            _dock.SetBackground(dockColor);
        }
        _themeProbeUntil = DateTime.UtcNow.AddMilliseconds(1200);
        RefreshAppearance();
        SystemThemeChanged?.Invoke();
    }

    private DateTime _themeProbeUntil;

    private void ResampleTaskbarColor()
    {
        if (_scan is null) return;
        Color dockColor = SampleDockColor(_scan);
        if (dockColor == _taskbarColor) return;
        _taskbarColor = dockColor;
        _dock.SetBackground(dockColor);
        RefreshAppearance();
    }

    private bool _samplingTrayColor;

    private void UpdateSystemTrayColor()
    {
        // The sampled colour is only used by the SystemTray theme. Skip the pixel reads otherwise.
        if (_settings.PanelTheme != PanelThemeMode.SystemTray || _samplingTrayColor) return;
        _samplingTrayColor = true;
        _ = Task.Run(() =>
        {
            try
            {
                if (!Native.TrySampleOverflowColor(out byte r, out byte g, out byte b)) return;
                var color = Color.FromArgb(255, r, g, b);
                _dispatcher.TryEnqueue(() =>
                {
                    if (_systemTrayColor == color) return;
                    _systemTrayColor = color;
                    Log.Info($"System tray panel colour sampled: {ThemeManager.ToHex(color)}.");
                    if (_settings.PanelTheme == PanelThemeMode.SystemTray) RefreshAppearance();
                });
            }
            finally
            {
                _samplingTrayColor = false;
            }
        });
    }

    private DateTime _lastTopmostLog;

    private void EnsureOnTop()
    {
        bool canLog = (DateTime.UtcNow - _lastTopmostLog).TotalSeconds >= 5;
        if (_dock.EnsureTopmost() && canLog)
        {
            _lastTopmostLog = DateTime.UtcNow;
            canLog = false;
            Log.Info("Restored topmost style on the taskbar strip.");
        }
        foreach (var panel in _panels)
        {
            bool panelFixed = panel.Window.EnsureTopmost();
            if (panelFixed && canLog)
            {
                _lastTopmostLog = DateTime.UtcNow;
                canLog = false;
                Log.Info($"Restored topmost style on {panel.Group.Name}.");
            }
        }
    }

    private void UpdatePress()
    {
        var cursor = Native.CursorPosition();
        bool down = Native.IsKeyDown(Native.VK_LBUTTON);

        if (!_dragging)
        {
            if (down)
            {
                int dx = cursor.X - _pressCursor.X;
                int dy = cursor.Y - _pressCursor.Y;
                if (dx * dx + dy * dy >= 36) StartDrag(cursor);
                return;
            }

            var tile = _pressTile!;
            var panel = _pressPanel;
            ClearPress();
            HandleClick(tile, panel);
            return;
        }

        _ghost.ShowAtCursor(cursor.X, cursor.Y);
        SetDropTarget(HitTestDrop(_pressTile!, _pressPanel, cursor), _pressTile);

        if (!down)
        {
            var tile = _pressTile!;
            var panel = _pressPanel;
            var drop = _dropTarget;
            ClearPress();
            ExecuteDrop(tile, panel, drop);
        }
    }

    private void SetDropTarget(DropTarget? target, TileVisual? source)
    {
        if (_dropTarget == target) return;
        if (_dropTarget is { } old)
        {
            old.Tile?.SetDropTarget(false);
            old.Panel?.Window.SetDropHighlight(false);
            if (old.InsertIndex >= 0) _dock.ShowInsertLine(false);
        }
        _dropTarget = target;
        if (target is { } now)
        {
            now.Tile?.SetDropTarget(true);
            now.Panel?.Window.SetDropHighlight(true);
            if (now.InsertIndex >= 0 && source is not null) ShowDockInsertLine(now.InsertIndex, source);
        }
    }

    private void ShowDockInsertLine(int insertIndex, TileVisual source)
    {
        int count = _dockTiles.Count;
        int sourceIndex = _dockTiles.IndexOf(source);
        if (count == 0 || sourceIndex < 0) return;
        int boundary = insertIndex <= sourceIndex ? insertIndex : insertIndex + 1;
        boundary = Math.Clamp(boundary, 0, count);
        double xPx;
        if (boundary == 0)
        {
            xPx = GetTileScreenRect(_dockTiles[0], null).Left;
        }
        else if (boundary >= count)
        {
            xPx = GetTileScreenRect(_dockTiles[count - 1], null).Right;
        }
        else
        {
            var leftTile = GetTileScreenRect(_dockTiles[boundary - 1], null);
            var rightTile = GetTileScreenRect(_dockTiles[boundary], null);
            xPx = (leftTile.Right + rightTile.Left) / 2.0;
        }
        double scale = _dock.Scale <= 0 ? 1.0 : _dock.Scale;
        double xDip = (xPx - _dock.WindowRectPx.Left) / scale;
        _dock.ShowInsertLine(true, xDip);
    }

    private void StartDrag(Native.POINT cursor)
    {
        HideDockPreview();
        _dragging = true;
        _hoverTimer.Stop();
        _hoverTile = null;
        _hoverPanel = null;
        _pressTile!.Root.Opacity = 0.5;
        _ghost.SetIcon(ItemVisualFactory.CreateNodeIcon(_pressTile.Node, 36, _icons, _ghost.Scale), _icons);
        _ghost.ShowAtCursor(cursor.X, cursor.Y);
    }

    private void ClearPress()
    {
        if (_pressTile is not null && _dragging) _pressTile.Root.Opacity = 1;
        SetDropTarget(null, null);
        _pressTile = null;
        _pressPanel = null;
        _dragging = false;
        _ghost.HideGhost();
    }

    private DropTarget? HitTestDrop(TileVisual source, PanelState? sourcePanel, Native.POINT cursor)
    {
        if (source.Node.Parent is null) return null;
        var container = source.Node.Parent;

        // An open panel accepts any item dragged from outside it, so a dock app or another
        // panel's item can be dropped anywhere on the panel card.
        for (int i = _panels.Count - 1; i >= 0; i--)
        {
            var panel = _panels[i];
            if (ReferenceEquals(panel, sourcePanel)) continue;
            if (!Contains(panel.Window.CardRectPx, cursor)) continue;
            if (!CanDropIntoPanel(source.Node, panel)) continue;
            return new DropTarget(null, panel);
        }

        IReadOnlyList<TileVisual> candidates;
        if (sourcePanel is null)
        {
            candidates = _dockTiles;
            // Moving an item along the strip: the gap between tiles shows an insertion line.
            // Only the centre of another app tile makes a new group when an app is dragged.
            if (Contains(_dock.WindowRectPx, cursor))
            {
                int insertIndex = 0;
                TileVisual? centerTile = null;
                foreach (var tile in _dockTiles)
                {
                    if (ReferenceEquals(tile, source)) continue;
                    if (!ReferenceEquals(tile.Node.Parent, container)) continue;
                    if (!IsTileValid(tile, null)) continue;
                    var rect = GetTileScreenRect(tile, null);
                    double center = rect.Left + rect.Width / 2.0;
                    if (cursor.X > center) insertIndex++;
                    if (source.Node.Kind == NodeKind.App && centerTile is null
                        && cursor.X >= rect.Left + rect.Width * 0.25 && cursor.X <= rect.Right - rect.Width * 0.25)
                    {
                        centerTile = tile;
                    }
                }
                if (centerTile is not null) return new DropTarget(centerTile, null);
                return new DropTarget(null, null, insertIndex);
            }
        }
        else
        {
            if (!_panels.Contains(sourcePanel)) return null;
            if (!Contains(sourcePanel.Window.CardRectPx, cursor)) return null;
            candidates = sourcePanel.Tiles;
        }

        foreach (var tile in candidates)
        {
            if (ReferenceEquals(tile, source)) continue;
            if (!ReferenceEquals(tile.Node.Parent, container)) continue;
            if (!IsTileValid(tile, sourcePanel)) continue;
            if (Contains(GetTileScreenRect(tile, sourcePanel), cursor)) return new DropTarget(tile, null);
        }
        return null;
    }

    private bool CanDropIntoPanel(TbagNode source, PanelState panel)
    {
        if (!_panels.Contains(panel)) return false;
        var group = panel.Group;
        if (ReferenceEquals(source, group)) return false;
        if (ReferenceEquals(source.Parent, group)) return false;
        // A group cannot be placed inside itself or one of its own subgroups.
        if (source.SelfAndDescendants().Any(n => ReferenceEquals(n, group))) return false;
        return true;
    }

    private void ExecuteDrop(TileVisual source, PanelState? sourcePanel, DropTarget? target)
    {
        if (target is not { } drop) return;
        if (!IsTileValid(source, sourcePanel)) return;

        if (drop.InsertIndex >= 0)
        {
            ExecuteDockMove(source, sourcePanel, drop.InsertIndex);
            return;
        }

        if (drop.Panel is { } dropPanel)
        {
            ExecuteDropOnPanel(source, dropPanel);
            return;
        }

        if (drop.Tile is not { } targetTile || ReferenceEquals(source, targetTile)) return;
        var src = source.Node;
        var tgt = targetTile.Node;
        if (src.Parent is null || tgt.Parent is null || !ReferenceEquals(src.Parent, tgt.Parent)) return;
        if (!IsTileValid(targetTile, sourcePanel)) return;

        Log.Info($"Drop {source.Node.Name} onto {tgt.Name} (panel={sourcePanel is not null}).");

        var container = src.Parent;
        if (_state.Root.FindNode(src.Id) is null || _state.Root.FindNode(tgt.Id) is null) return;

        if (src.Kind == NodeKind.Group)
        {
            // Moving a whole group over another taskbar item only changes its place.
            // A group never joins a single app or another group.
            int groupTargetIndex = container.Children.IndexOf(tgt);
            int groupSourceIndex = container.Children.IndexOf(src);
            if (groupTargetIndex < 0 || groupSourceIndex < 0 || groupTargetIndex == groupSourceIndex) return;
            container.Children.RemoveAt(groupSourceIndex);
            int insertAt = Math.Clamp(groupTargetIndex, 0, container.Children.Count);
            container.Children.Insert(insertAt, src);
            Log.Info($"Moved group {src.Name} next to {tgt.Name}.");

            _state.Root.FixParentLinks();
            _store.Save(_state);
            RefreshDock();
            if (sourcePanel is not null)
            {
                TbagNode? reopen = container.IsRoot ? null : (IsInTree(container) ? container : null);
                ReopenChainTo(reopen);
                if (reopen is not null) _panelHoldUntil = DateTime.UtcNow.AddMilliseconds(1600);
            }
            return;
        }

        TbagNode openGroup;
        if (src.Kind == NodeKind.App && tgt.Kind == NodeKind.Group)
        {
            // Drop an app onto a group: add it to that group.
            container.Children.Remove(src);
            tgt.Children.Add(src);
            src.Parent = tgt;
            openGroup = tgt;
            Log.Info($"Added {src.Name} to {tgt.Name}.");
        }
        else
        {
            // Drop app on app: make a new group at the target's place.
            int targetIndex = container.Children.IndexOf(tgt);
            int sourceIndex = container.Children.IndexOf(src);
            if (targetIndex < 0 || sourceIndex < 0) return;

            var group = TbagNode.NewGroup(NextGroupName());
            container.Children.Remove(src);
            container.Children.Remove(tgt);
            int insertAt = Math.Clamp(targetIndex - (sourceIndex < targetIndex ? 1 : 0), 0, container.Children.Count);
            group.Parent = container;
            group.Children.Add(tgt);
            group.Children.Add(src);
            tgt.Parent = group;
            src.Parent = group;
            container.Children.Insert(insertAt, group);
            openGroup = group;
            Log.Info($"Created {group.Name}: {tgt.Name} + {src.Name}.");
        }

        _state.Root.FixParentLinks();
        _store.Save(_state);
        RefreshDock();
        ReopenChainTo(openGroup);
        // A newly created group shifts the strip, so the cursor may no longer be over its tile.
        // Keep the new panel open briefly so the result is clearly visible.
        _panelHoldUntil = DateTime.UtcNow.AddMilliseconds(1600);
    }

    private void ExecuteDockMove(TileVisual source, PanelState? sourcePanel, int insertIndex)
    {
        var src = source.Node;
        if (sourcePanel is not null) return;
        var parent = src.Parent;
        if (parent is null) return;
        int srcIndex = parent.Children.IndexOf(src);
        if (srcIndex < 0) return;
        if (insertIndex == srcIndex) return;
        parent.Children.RemoveAt(srcIndex);
        int at = Math.Clamp(insertIndex, 0, parent.Children.Count);
        parent.Children.Insert(at, src);
        _state.Root.FixParentLinks();
        _store.Save(_state);
        RefreshDock();
        Log.Info($"Moved {src.Name} to position {at + 1}.");
    }

    private void ExecuteDropOnPanel(TileVisual source, PanelState panel)
    {
        var src = source.Node;
        var group = panel.Group;
        if (src.Parent is null || !CanDropIntoPanel(src, panel)) return;
        if (_state.Root.FindNode(src.Id) is null || _state.Root.FindNode(group.Id) is null) return;

        Log.Info($"Drop {src.Name} onto open panel {group.Name}.");
        src.Parent.Children.Remove(src);
        group.Children.Add(src);
        src.Parent = group;

        _state.Root.FixParentLinks();
        _store.Save(_state);
        RefreshDock();
        ReopenChainTo(group);
        _panelHoldUntil = DateTime.UtcNow.AddMilliseconds(1600);
        Log.Info($"Added {src.Name} to {group.Name}.");
    }

    private string NextGroupName()
    {
        // Use the lowest default group number that is not in the tree, so numbering starts
        // again from 1 after groups were removed or renamed.
        string pattern = Strings.T("group_default");
        int brace = pattern.IndexOf('{');
        string prefix = brace > 0 ? pattern[..brace] : "Group ";
        var used = new HashSet<int>();
        foreach (var node in _state.Root.Descendants())
        {
            if (node.Kind != NodeKind.Group) continue;
            string name = node.Name.Trim();
            if (name.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)
                && int.TryParse(name.AsSpan(prefix.Length), out int number) && number > 0)
            {
                used.Add(number);
            }
        }
        int next = 1;
        while (used.Contains(next)) next++;
        _state.NextGroupNumber = next + 1;
        return Strings.F("group_default", next);
    }

    private void ReopenChainTo(TbagNode? target)
    {
        ClosePanels();
        if (target is null) return;
        _state.Root.FixParentLinks();

        var chain = new List<TbagNode>();
        for (var cur = target; cur is not null && !cur.IsRoot; cur = cur.Parent)
        {
            if (cur.Kind != NodeKind.Group) return;
            chain.Add(cur);
        }
        if (chain.Count == 0) return;
        chain.Reverse();
        if (!_state.Root.Children.Contains(chain[0])) return;

        PanelState? parent = null;
        foreach (var group in chain)
        {
            if (parent is null)
            {
                parent = CreatePanel(group, null, group);
            }
            else
            {
                if (!parent.Group.Children.Contains(group)) break;
                parent = CreatePanel(group, parent, group);
            }
        }
    }

    private void UpdateOutside()
    {
        if (_rootPanel is null || _dragging || IsUiBusy) return;
        if (!_panels.Contains(_rootPanel))
        {
            _rootPanel = null;
            return;
        }

        var cursor = Native.CursorPosition();
        bool inside = false;
        foreach (var panel in _panels)
        {
            if (Contains(panel.Window.CardRectPx, cursor))
            {
                inside = true;
                break;
            }
        }
        if (!inside && Contains(GetDockTileRect(_rootPanel.AnchorNode), cursor)) inside = true;
        // Keep the panel open while the pointer is on the hover preview it opened.
        if (!inside && _preview.IsShown && Contains(_preview.WindowRectPx, cursor)) inside = true;
        if (inside)
        {
            _outsideSince = null;
            return;
        }

        if (Native.IsKeyDown(Native.VK_LBUTTON) || Native.IsKeyDown(Native.VK_RBUTTON))
        {
            // A click outside the panels closes them immediately.
            ClosePanels();
            _outsideSince = null;
            return;
        }

        if (DateTime.UtcNow < _panelHoldUntil)
        {
            _outsideSince = null;
            return;
        }

        if (_outsideSince is null)
        {
            _outsideSince = DateTime.UtcNow;
        }
        else if ((DateTime.UtcNow - _outsideSince.Value).TotalMilliseconds > 320)
        {
            ClosePanels();
            _outsideSince = null;
        }
    }

    private static bool Contains(Native.RECT rect, Native.POINT pt)
        => rect.Right > rect.Left && rect.Bottom > rect.Top
           && pt.X >= rect.Left && pt.X < rect.Right && pt.Y >= rect.Top && pt.Y < rect.Bottom;

    // ---- Context menu and group editing ----------------------------------------------------

    public void ShowContextMenu(TileVisual tile, PanelState? panel, FrameworkElement anchor, Point position)
    {
        if (!IsTileValid(tile, panel)) return;
        var node = tile.Node;

        // Apps get the normal Windows taskbar menu (jump list, pin/unpin, close).
        // Hold Shift for TBAG's own app menu, which keeps "Remove from group".
        if (node.Kind == NodeKind.App && node.App is not null
            && !Native.IsKeyDown(Native.VK_SHIFT)
            && TryShowNativeAppMenu(node.App, closePanels: panel is null))
        {
            return;
        }

        // Open panels are always on top and would cover this menu, so close them when
        // the menu comes from the strip or a dock tile.
        if (panel is null) ClosePanels();

        var flyout = new MenuFlyout();

        if (node.Kind == NodeKind.App && node.App is not null)
        {
            var open = new MenuFlyoutItem { Text = Strings.T("open") };
            open.Click += (_, _) =>
            {
                ClosePanels();
                AppLauncher.Invoke(node.App);
            };
            flyout.Items.Add(open);

            if (node.Parent is not null && !node.Parent.IsRoot)
            {
                var remove = new MenuFlyoutItem { Text = Strings.T("remove_from_group") };
                remove.Click += (_, _) => RemoveFromGroup(node);
                flyout.Items.Add(remove);
            }
        }
        else if (node.Kind == NodeKind.Group)
        {
            var open = new MenuFlyoutItem { Text = Strings.T("open_group") };
            open.Click += (_, _) => ReopenChainTo(node);
            flyout.Items.Add(open);

            if (node.Parent is not null && !node.IsRoot)
            {
                var ungroup = new MenuFlyoutItem { Text = Strings.T("ungroup") };
                ungroup.Click += (_, _) => UngroupNode(node);
                flyout.Items.Add(ungroup);
            }
        }

        flyout.Items.Add(new MenuFlyoutSeparator());
        var exit = new MenuFlyoutItem { Text = Strings.T("exit_tbag") };
        exit.Click += (_, _) => ExitTbag();
        flyout.Items.Add(exit);

        flyout.Closed += (_, _) => _menuOpen = false;
        _menuOpen = true;
        try
        {
            flyout.ShowAt(anchor, new FlyoutShowOptions { Position = position });
        }
        catch (Exception ex)
        {
            _menuOpen = false;
            Log.Error("Could not open context menu.", ex);
        }
    }

    private void CheckNativeMenu()
    {
        if (_nativeMenuHwnd != IntPtr.Zero)
        {
            if (!Native.IsWindowVisible(_nativeMenuHwnd) || Native.IsWindowCloaked(_nativeMenuHwnd))
            {
                // The native taskbar jump list closed; let the panel follow the cursor again.
                _nativeMenuHwnd = IntPtr.Zero;
                _menuOpen = false;
            }
            return;
        }
        if (DateTime.UtcNow > _pendingJumpListUntil)
        {
            _hasJumpListMoveTo = false;
            return;
        }
        IntPtr jumpList = Native.FindJumpListAbove(_pendingJumpListX, _pendingJumpListY);
        if (jumpList == IntPtr.Zero) return;
        _nativeMenuHwnd = jumpList;
        _menuOpen = true;
        _pendingJumpListUntil = default;
        MoveJumpListToClickPoint(jumpList, hideDuringMove: true);
    }

    private void MoveJumpListToClickPoint(IntPtr jumpList, bool hideDuringMove)
    {
        if (!_hasJumpListMoveTo) return;
        _hasJumpListMoveTo = false;
        Native.MoveWindowTo(jumpList, _jumpListMoveTo.X, _jumpListMoveTo.Y, hideDuringMove);
    }

    private bool TryShowNativeAppMenu(AppInfo app, bool closePanels)
    {
        if (_scan is null || !_scan.ButtonRects.TryGetValue(app.Key, out var rect)) return false;
        if (rect.Width <= 0 || rect.Height <= 0) return false;

        Log.Info($"Showing the Windows taskbar menu for {app.Name}.");
        if (closePanels) ClosePanels();
        Native.POINT original = Native.CursorPosition();
        // Right-clicks inside a group panel should open the menu at the clicked icon,
        // not at the real taskbar button below the strip.
        _hasJumpListMoveTo = !closePanels;
        _jumpListMoveTo = original;

        // The real taskbar button sits under the TBAG strip. Hide the strip only for the
        // right-click itself, then show it again at once so the original taskbar never shows.
        _dock.HideDock();
        int centerX = rect.Left + rect.Width / 2;
        Native.RightClickAt(centerX, rect.Top + rect.Height / 2);
        // The jump list is created a moment after the click. Wait for it in a tight loop so
        // it can be hidden and moved to the panel before it shows at the taskbar.
        IntPtr jumpList = IntPtr.Zero;
        long deadline = Environment.TickCount64 + 350;
        while (Environment.TickCount64 < deadline)
        {
            jumpList = Native.FindJumpListAbove(centerX, rect.Top);
            if (jumpList != IntPtr.Zero) break;
            Thread.Sleep(2);
        }
        Native.SetCursorPos(original.X, original.Y);
        _dock.ShowDock();
        if (jumpList != IntPtr.Zero)
        {
            // Keep the open panel alive while the native menu is shown.
            _nativeMenuHwnd = jumpList;
            _menuOpen = true;
            MoveJumpListToClickPoint(jumpList, hideDuringMove: !closePanels);
        }
        else
        {
            // The jump list can appear later still; keep checking on the tick.
            _pendingJumpListX = centerX;
            _pendingJumpListY = rect.Top;
            _pendingJumpListUntil = DateTime.UtcNow.AddMilliseconds(1800);
        }
        return true;
    }

    public TbagSettings Settings => _settings;
    public PanelTheme CurrentTheme => _currentTheme;
    public IconService Icons => _icons;

    public IReadOnlyList<(TbagNode Group, int Depth)> GetUserGroups()
    {
        var groups = new List<(TbagNode Group, int Depth)>();
        void Walk(TbagNode parent, int depth)
        {
            foreach (var child in parent.Children)
            {
                if (child.Kind != NodeKind.Group) continue;
                groups.Add((child, depth));
                Walk(child, depth + 1);
            }
        }
        Walk(_state.Root, 0);
        return groups;
    }

    /// <summary>Re-applies the panel theme after the Windows light/dark setting changes.</summary>
    public void RefreshSystemTheme()
    {
        RefreshAppearance();
    }

    public void ApplySettings()
    {
        _store.SaveSettings(_settings);
        if (_settings.PanelTheme == PanelThemeMode.SystemTray) UpdateSystemTrayColor();
        bool labelsChanged = _appliedLabels != _settings.ShowLabels;
        _appliedLabels = _settings.ShowLabels;
        RefreshAppearance();
        ApplyHoverSetting();
        if (labelsChanged)
        {
            var chain = CurrentChainIds();
            if (chain.Count > 0) RestoreChain(chain);
        }
    }

    public void ShowSettings()
    {
        if (!_dispatcher.HasThreadAccess)
        {
            _dispatcher.TryEnqueue(ShowSettings);
            return;
        }
        if (_settingsWindow is not null)
        {
            _settingsWindow.Activate();
            return;
        }

        var window = new SettingsWindow(this);
        _settingsWindow = window;
        window.Closed += (_, _) =>
        {
            if (ReferenceEquals(_settingsWindow, window)) _settingsWindow = null;
        };
        window.Activate();
        Log.Info("Settings opened.");
    }

    private void ExitTbag()
    {
        Log.Info("TBAG exit requested from menu.");
        try
        {
            _tickTimer.Stop();
            _hoverTimer.Stop();
            ClosePanels();
            _settingsWindow?.Close();
            _settingsWindow = null;
            _ghost.Close();
            _dock.Close();
            _tray?.Dispose();
            _tray = null;
        }
        catch
        {
            // Windows are being torn down anyway.
        }
        // Application.Exit() alone can leave an unpackaged WinUI app alive while timers exist.
        Environment.Exit(0);
    }

    public void RenameGroup(TbagNode node, string requestedName)
    {
        if (!IsInTree(node) || node.Kind != NodeKind.Group || ReferenceEquals(node, _state.Root)) return;
        string name = requestedName.Trim();
        if (name.Length == 0 || name == node.Name) return;

        string oldName = node.Name;
        node.Name = name;
        _store.Save(_state);
        foreach (var panel in _panels)
        {
            if (ReferenceEquals(panel.Group, node)) panel.Window.RefreshTitle(name);
        }
        ApplyHoverSetting();
        Log.Info($"Renamed group {oldName} to {name}.");
    }

    public void AddFilesToGroup(TbagNode group)
    {
        if (group.Kind != NodeKind.Group || ReferenceEquals(group, _state.Root) || !IsInTree(group)) return;

        // Close the panels first so the file picker is not covered by topmost popups.
        ClosePanels();
        _hoverTimer.Stop();
        _hoverTile = null;
        _hoverPanel = null;

        _pickerOpen = true;
        string[] selected;
        try
        {
            string desktop = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
            using var dialog = new System.Windows.Forms.OpenFileDialog
            {
                Title = Strings.T("add_files"),
                Filter = Strings.T("filter_all_files") + "|*.*|" + Strings.T("filter_shortcuts") + "|*.lnk;*.exe",
                FilterIndex = 1,
                Multiselect = true,
                CheckFileExists = true,
                DereferenceLinks = false,
                RestoreDirectory = true,
                InitialDirectory = Directory.Exists(desktop) ? desktop : "",
            };
            var result = dialog.ShowDialog(new WindowOwner(_dock.Hwnd));
            selected = result == System.Windows.Forms.DialogResult.OK ? dialog.FileNames : Array.Empty<string>();
        }
        catch (Exception ex)
        {
            Log.Error("Could not open the file picker.", ex);
            selected = Array.Empty<string>();
        }
        finally
        {
            _pickerOpen = false;
        }

        int added = 0;
        foreach (string rawPath in selected)
        {
            string path = rawPath.Trim();
            if (path.Length == 0 || !File.Exists(path)) continue;
            string key = "file:" + path;
            if (group.Children.Any(c => c.Kind == NodeKind.App && c.App is not null
                && string.Equals(c.App.Key, key, StringComparison.OrdinalIgnoreCase))) continue;

            var item = TbagNode.NewApp(CreateFileItem(path));
            item.Parent = group;
            group.Children.Add(item);
            added++;
        }

        if (added > 0)
        {
            _state.Root.FixParentLinks();
            _store.Save(_state);
            Log.Info($"Added {added} file item(s) to {group.Name}.");
            RefreshDock();
        }

        if (IsInTree(group))
        {
            ReopenChainTo(group);
            _panelHoldUntil = DateTime.UtcNow.AddMilliseconds(1600);
        }
    }

    private static AppInfo CreateFileItem(string path)
    {
        string ext = Path.GetExtension(path);
        bool isShortcut = ext.Equals(".lnk", StringComparison.OrdinalIgnoreCase);
        bool isExe = ext.Equals(".exe", StringComparison.OrdinalIgnoreCase);

        string? display = TaskbarService.GetShellDisplayName(path);
        string name = string.IsNullOrWhiteSpace(display) ? Path.GetFileName(path) : display.Trim();
        if ((isShortcut || isExe) && name.EndsWith(ext, StringComparison.OrdinalIgnoreCase))
        {
            name = name[..^ext.Length];
        }
        if (string.IsNullOrWhiteSpace(name)) name = Path.GetFileName(path);

        return new AppInfo
        {
            Key = "file:" + path,
            AppId = "file:" + path,
            Name = name,
            ShortcutPath = isShortcut ? path : null,
            ExePath = isShortcut ? null : path,
            IconSource = "path:" + path,
            IsFile = true,
        };
    }

    private sealed class WindowOwner : System.Windows.Forms.IWin32Window
    {
        public IntPtr Handle { get; }
        public WindowOwner(IntPtr handle) => Handle = handle;
    }

    public void UngroupNode(TbagNode node)
    {
        var parent = node.Parent;
        if (parent is null || node.Kind != NodeKind.Group || ReferenceEquals(node, _state.Root)) return;
        int index = parent.Children.IndexOf(node);
        if (index < 0) return;

        parent.Children.RemoveAt(index);
        var children = node.Children.ToList();
        node.Children.Clear();
        foreach (var child in children)
        {
            parent.Children.Insert(index++, child);
            child.Parent = parent;
        }

        _state.Root.FixParentLinks();
        _store.Save(_state);
        RefreshDock();
        Log.Info($"Ungrouped {node.Name}.");

        TbagNode? reopen = parent.IsRoot ? null : (IsInTree(parent) ? parent : null);
        ReopenChainTo(reopen);
    }

    public void RemoveFromGroup(TbagNode node)
    {
        var parent = node.Parent;
        if (parent is null || parent.IsRoot || node.Kind != NodeKind.App) return;

        parent.Children.Remove(node);
        node.Parent = _state.Root;
        _state.Root.Children.Add(node);

        TbagNode? reopen = parent;
        while (reopen is not null && !reopen.IsRoot && reopen.Children.Count == 0)
        {
            var grandParent = reopen.Parent;
            grandParent?.Children.Remove(reopen);
            reopen = grandParent;
        }

        _state.Root.FixParentLinks();
        _store.Save(_state);
        RefreshDock();
        Log.Info($"Removed {node.Name} from its group.");

        TbagNode? target = (reopen is null || reopen.IsRoot || reopen.Children.Count == 0 || !IsInTree(reopen)) ? null : reopen;
        ReopenChainTo(target);
    }

    private bool IsInTree(TbagNode node)
    {
        if (ReferenceEquals(node, _state.Root)) return true;
        return _state.Root.Descendants().Any(n => ReferenceEquals(n, node));
    }
}
