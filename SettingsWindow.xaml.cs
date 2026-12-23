using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Documents;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Windows.Foundation;
using Windows.Graphics;
using Windows.System;
using Windows.UI;
using WinRT.Interop;
using XamlPath = Microsoft.UI.Xaml.Shapes.Path;

namespace TBAG;

/// <summary>Settings window: panel theme, mouse hover, Start with Windows, and the group organizer.</summary>
public sealed partial class SettingsWindow : Window
{
    // The organizer preview is the real group panel scaled up, so tiles and text are easier to see.
    private const double PreviewCell = 80;
    private const double PreviewIconSize = 48;
    private const double PreviewPadding = 18;
    private const double PreviewHeaderHeight = 34;
    private const double PreviewMinSize = 256;
    private const double PreviewTitleFontSize = 16;
    private const int PreviewMaxRows = 3;
    private const double PreviewMoreHeight = 28;
    private const double CheckerSize = 12;
    private static readonly Color CheckerLight = Color.FromArgb(0xFF, 0x4A, 0x4A, 0x4A);
    private static readonly Color CheckerDark = Color.FromArgb(0xFF, 0x3A, 0x3A, 0x3A);

    // The organizer lays group cards out in 1-4 columns, depending on the available width.
    private const double GroupGap = 12;
    private const double GroupMinCardWidth = 300;
    private const int GroupMaxColumns = 4;
    private const double GroupGridMaxWidth = 1716;

    // Radio button order in the XAML. Enum values stay stable for saved settings.
    private static readonly PanelThemeMode[] ThemeOptionModes =
    {
        PanelThemeMode.Taskbar,
        PanelThemeMode.SystemTray,
        PanelThemeMode.System,
        PanelThemeMode.Light,
        PanelThemeMode.Dark,
        PanelThemeMode.Transparent,
        PanelThemeMode.Custom,
    };

    private readonly TbagController _controller;
    private readonly List<Grid> _groupRows = new();
    private bool _loading;
    private bool _updatingRgb;
    private bool _uiReady;
    private bool _wasActive;
    private int _groupColumns;
    private int _minWidth;
    private int _minHeight;
    private bool _clampingSize;
    private bool _lightTheme;

    public SettingsWindow(TbagController controller)
    {
        _controller = controller;
        InitializeComponent();
        ApplyLanguage();
        Title = Strings.T("window_title");
        ApplyWindowTheme();

        ExtendsContentIntoTitleBar = true;
        SetTitleBar(TitleBar);
        Root.Loaded += (_, _) => RefreshGroups();
        UpdateVersionText.Text = Strings.F("installed_version", UpdateService.CurrentVersion);

        try
        {
            AppWindow.SetIcon(Path.Combine(AppContext.BaseDirectory, "Assets", "TBAG.ico"));
        }
        catch
        {
            // The default icon is fine if the asset is missing.
        }
        SizeAndCenter();
        AppWindow.Changed += OnAppWindowChanged;
        Activated += OnActivated;
        _controller.ThemeChanged += OnControllerThemeChanged;
        _controller.SystemThemeChanged += OnSystemThemeChanged;
        Closed += (_, _) =>
        {
            _controller.ThemeChanged -= OnControllerThemeChanged;
            _controller.SystemThemeChanged -= OnSystemThemeChanged;
        };
        LoadFromSettings();
    }

    /// <summary>Sets every visible text to the Windows display language.</summary>
    private void ApplyLanguage()
    {
        bool wasLoading = _loading;
        _loading = true;
        SettingsTitleText.Text = Strings.T("settings_title");
        SettingsSubtitleText.Text = Strings.T("settings_subtitle");
        AppearanceTitleText.Text = Strings.T("appearance_title");
        AppearanceSubtitleText.Text = Strings.T("appearance_subtitle");
        BackgroundColourLabel.Text = Strings.T("bg_color");
        BackgroundColourDesc.Text = Strings.T("bg_color_desc");
        PanelCornersLabel.Text = Strings.T("panel_corners");
        string[] themeKeys = { "theme_taskbar", "theme_tray", "theme_system", "theme_light", "theme_dark", "theme_transparent", "theme_custom" };
        for (int i = 0; i < themeKeys.Length && i < ThemeOptions.Items.Count; i++)
        {
            ThemeOptions.Items[i] = Strings.T(themeKeys[i]);
        }
        string[] cornerKeys = { "corners_rounded", "corners_straight", "corners_none" };
        for (int i = 0; i < cornerKeys.Length && i < CornersOptions.Items.Count; i++)
        {
            CornersOptions.Items[i] = Strings.T(cornerKeys[i]);
        }
        CustomColorLabel.Text = Strings.T("custom_color");
        RedLabel.Text = Strings.T("red");
        GreenLabel.Text = Strings.T("green");
        BlueLabel.Text = Strings.T("blue");
        LabelsTitleText.Text = Strings.T("labels_title");
        LabelsDescText.Text = Strings.T("labels_desc");
        OrganizeTitleText.Text = Strings.T("organize_title");
        OrganizeSubtitleText.Text = Strings.T("organize_subtitle");
        OrganizeDescText.Text = Strings.T("organize_desc");
        HoverTitleText.Text = Strings.T("hover_title");
        HoverDescText.Text = Strings.T("hover_desc");
        StartupTitleText.Text = Strings.T("startup_title");
        StartupDescText.Text = Strings.T("startup_desc");
        UpdatesTitleText.Text = Strings.T("updates_title");
        UpdatesSubtitle.Text = Strings.T("updates_subtitle");
        DevelopedByText.Inlines.Clear();
        DevelopedByText.Inlines.Add(new Run { Text = Strings.T("developed_by") });
        var developer = new Hyperlink { NavigateUri = new Uri("https://github.com/Javi8px") };
        developer.Inlines.Add(new Run { Text = "Javi8px" });
        DevelopedByText.Inlines.Add(developer);
        CheckUpdatesButton.Content = Strings.T("check_updates");
        InstallUpdateButton.Content = _availableUpdate is not null
            ? Strings.F("update_install_version", _availableUpdate.LatestVersion)
            : Strings.T("update_install_version_generic");
        DonateButton.Content = Strings.T("donate");
        LabelsStateText.Text = LabelsToggle.IsOn ? Strings.T("on") : Strings.T("off");
        HoverStateText.Text = HoverOpensToggle.IsOn ? Strings.T("on") : Strings.T("off");
        StartupStateText.Text = StartupToggle.IsOn ? Strings.T("on") : Strings.T("off");
        _loading = wasLoading;
    }

    private void OnControllerThemeChanged()
    {
        if (_uiReady) RefreshGroups();
    }

    private void OnSystemThemeChanged()
    {
        ApplyWindowTheme();
    }

    /// <summary>Makes the Settings window follow the Windows light or dark app theme.</summary>
    private void ApplyWindowTheme()
    {
        _lightTheme = ThemeManager.IsSystemLightTheme();
        bool light = _lightTheme;
        Root.RequestedTheme = light ? ElementTheme.Light : ElementTheme.Dark;
        SetBrush("WindowBg", light ? Color.FromArgb(0xFF, 0xF3, 0xF3, 0xF3) : Color.FromArgb(0xFF, 0x20, 0x20, 0x20));
        Root.Background = ThemeBrush("WindowBg");
        TitleBar.Background = ThemeBrush("WindowBg");
        SetBrush("TextPrimary", light ? Color.FromArgb(0xFF, 0x1A, 0x1A, 0x1A) : Color.FromArgb(0xFF, 0xF3, 0xF3, 0xF3));
        SetBrush("TextSecondary", light ? Color.FromArgb(0xFF, 0x5A, 0x5A, 0x5A) : Color.FromArgb(0xFF, 0xB8, 0xB8, 0xB8));
        SetBrush("TextMuted", light ? Color.FromArgb(0xFF, 0x5A, 0x5A, 0x5A) : Color.FromArgb(0xAA, 0xFF, 0xFF, 0xFF));
        SetBrush("TextFaint", light ? Color.FromArgb(0xFF, 0x66, 0x66, 0x66) : Color.FromArgb(0x99, 0xFF, 0xFF, 0xFF));
        SetBrush("ItemText", light ? Color.FromArgb(0xE6, 0x1A, 0x1A, 0x1A) : Color.FromArgb(0xE6, 0xFF, 0xFF, 0xFF));
        SetBrush("Dot", light ? Color.FromArgb(0x80, 0x1A, 0x1A, 0x1A) : Color.FromArgb(0x80, 0xFF, 0xFF, 0xFF));
        SetBrush("CardBg", light ? Color.FromArgb(0xFF, 0xFF, 0xFF, 0xFF) : Color.FromArgb(0xFF, 0x2B, 0x2B, 0x2B));
        SetBrush("CardBorder", light ? Color.FromArgb(0x14, 0x00, 0x00, 0x00) : Color.FromArgb(0x14, 0xFF, 0xFF, 0xFF));
        SetBrush("GroupCardBg", light ? Color.FromArgb(0xFF, 0xFF, 0xFF, 0xFF) : Color.FromArgb(0xFF, 0x33, 0x33, 0x33));
        SetBrush("GroupCardBorder", light ? Color.FromArgb(0x14, 0x00, 0x00, 0x00) : Color.FromArgb(0x14, 0xFF, 0xFF, 0xFF));
        ConfigureTitleBar();
        if (_uiReady) RefreshGroups();
    }

    private void SetBrush(string key, Color color)
    {
        if (Root.Resources.TryGetValue(key, out object? value) && value is SolidColorBrush brush)
        {
            brush.Color = color;
        }
        else
        {
            Root.Resources[key] = new SolidColorBrush(color);
        }
    }

    private SolidColorBrush ThemeBrush(string key) =>
        Root.Resources.TryGetValue(key, out object? value) && value is SolidColorBrush brush
            ? brush
            : new SolidColorBrush(Color.FromArgb(0, 0, 0, 0));

    private void ConfigureTitleBar()
    {
        if (AppWindow.TitleBar is not { } bar) return;
        bar.ButtonBackgroundColor = Color.FromArgb(0, 0, 0, 0);
        bar.ButtonInactiveBackgroundColor = Color.FromArgb(0, 0, 0, 0);
        if (_lightTheme)
        {
            bar.ButtonForegroundColor = Color.FromArgb(0xFF, 0x1A, 0x1A, 0x1A);
            bar.ButtonInactiveForegroundColor = Color.FromArgb(0x66, 0x00, 0x00, 0x00);
            bar.ButtonHoverBackgroundColor = Color.FromArgb(0x14, 0x00, 0x00, 0x00);
            bar.ButtonHoverForegroundColor = Color.FromArgb(0xFF, 0x00, 0x00, 0x00);
            bar.ButtonPressedBackgroundColor = Color.FromArgb(0x22, 0x00, 0x00, 0x00);
            bar.ButtonPressedForegroundColor = Color.FromArgb(0xFF, 0x00, 0x00, 0x00);
        }
        else
        {
            bar.ButtonForegroundColor = Color.FromArgb(0xFF, 0xF2, 0xF2, 0xF2);
            bar.ButtonInactiveForegroundColor = Color.FromArgb(0x66, 0xFF, 0xFF, 0xFF);
            bar.ButtonHoverBackgroundColor = Color.FromArgb(0x1A, 0xFF, 0xFF, 0xFF);
            bar.ButtonHoverForegroundColor = Color.FromArgb(0xFF, 0xFF, 0xFF, 0xFF);
            bar.ButtonPressedBackgroundColor = Color.FromArgb(0x30, 0xFF, 0xFF, 0xFF);
            bar.ButtonPressedForegroundColor = Color.FromArgb(0xFF, 0xFF, 0xFF, 0xFF);
        }
    }

    private void SizeAndCenter()
    {
        // Standard opening size, close to the size in the Settings reference screenshot.
        int width = 1000;
        int height = 1040;
        IntPtr hwnd = WindowNative.GetWindowHandle(this);
        Native.RECT work = Native.GetMonitorWorkArea(hwnd);
        if (work.Right <= work.Left || work.Bottom <= work.Top)
        {
            work = new Native.RECT { Left = 0, Top = 0, Right = 1920, Bottom = 1080 };
        }
        width = Math.Min(width, Math.Max(480, work.Width - 48));
        height = Math.Min(height, Math.Max(420, work.Height - 48));
        _minWidth = width;
        _minHeight = height;
        int x = work.Left + Math.Max(0, (work.Width - width) / 2);
        int y = work.Top + Math.Max(0, (work.Height - height) / 2);
        AppWindow.MoveAndResize(new RectInt32(x, y, width, height));
    }

    private void OnAppWindowChanged(AppWindow sender, AppWindowChangedEventArgs args)
    {
        if (_clampingSize || _minWidth <= 0 || _minHeight <= 0) return;
        var size = sender.Size;
        int width = Math.Max(size.Width, _minWidth);
        int height = Math.Max(size.Height, _minHeight);
        if (width == size.Width && height == size.Height) return;
        _clampingSize = true;
        try
        {
            sender.Resize(new Windows.Graphics.SizeInt32(width, height));
        }
        finally
        {
            _clampingSize = false;
        }
    }

    private void LoadFromSettings()
    {
        _loading = true;
        var savedMode = _controller.Settings.PanelTheme;
        if (Array.IndexOf(ThemeOptionModes, savedMode) < 0)
        {
            // Light and Dark are no longer offered; keep old settings usable via Follow Windows theme.
            savedMode = PanelThemeMode.System;
            _controller.Settings.PanelTheme = savedMode;
            _controller.ApplySettings();
        }
        ThemeOptions.SelectedIndex = Array.IndexOf(ThemeOptionModes, savedMode);
        CornersOptions.SelectedIndex = _controller.Settings.NoPanelBorder ? 2 : (_controller.Settings.SquareCorners ? 1 : 0);
        CustomColorPanel.Visibility = savedMode == PanelThemeMode.Custom
            ? Visibility.Visible
            : Visibility.Collapsed;
        var customColor = ThemeManager.ParseColor(
            _controller.Settings.CustomPanelColor,
            Color.FromArgb(0xF2, 0x24, 0x24, 0x24));
        CustomColorPicker.Color = customColor;
        UpdateRgbBoxes(customColor);
        HoverOpensToggle.IsOn = _controller.Settings.HoverOpensGroups;
        LabelsToggle.IsOn = _controller.Settings.ShowLabels;
        StartupToggle.IsOn = StartupManager.IsEnabled();
        _loading = false;
        _uiReady = true;
        RefreshGroups();
    }

    private void OnActivated(object sender, WindowActivatedEventArgs args)
    {
        bool active = args.WindowActivationState != WindowActivationState.Deactivated;
        if (active && !_wasActive)
        {
            // Pick up changes made on the taskbar while this window was in the background.
            _loading = true;
            HoverOpensToggle.IsOn = _controller.Settings.HoverOpensGroups;
            LabelsToggle.IsOn = _controller.Settings.ShowLabels;
            CornersOptions.SelectedIndex = _controller.Settings.NoPanelBorder ? 2 : (_controller.Settings.SquareCorners ? 1 : 0);
            StartupToggle.IsOn = StartupManager.IsEnabled();
            _loading = false;
            RefreshGroups();
        }
        _wasActive = active;
    }

    private void RefreshGroups()
    {
        if (!_uiReady) return;
        GroupsHost.Children.Clear();
        _groupRows.Clear();
        _groupColumns = 0;
        var groups = _controller.GetUserGroups();
        if (groups.Count == 0)
        {
            GroupsHost.Children.Add(new TextBlock
            {
                Text = Strings.T("no_groups"),
                Foreground = ThemeBrush("TextMuted"),
                TextWrapping = TextWrapping.Wrap,
            });
            return;
        }

        double width = GroupsHost.ActualWidth > 0 ? GroupsHost.ActualWidth : 928;
        int columns = ComputeGroupColumns(width);
        _groupColumns = columns;
        double rowWidth = Math.Min(width, GroupGridMaxWidth);

        for (int start = 0; start < groups.Count; start += columns)
        {
            var row = new Grid
            {
                ColumnSpacing = GroupGap,
                Width = rowWidth,
                HorizontalAlignment = HorizontalAlignment.Left,
            };
            for (int c = 0; c < columns; c++)
            {
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            }
            for (int c = 0; c < columns; c++)
            {
                int index = start + c;
                if (index >= groups.Count) break;
                var (group, depth) = groups[index];
                var card = CreateGroupRow(group, depth);
                Grid.SetColumn(card, c);
                row.Children.Add(card);
            }
            _groupRows.Add(row);
            GroupsHost.Children.Add(row);
        }
    }

    private void OnGroupsHostSizeChanged(object sender, SizeChangedEventArgs e)
    {
        if (!_uiReady) return;
        double width = GroupsHost.ActualWidth;
        if (width <= 0) return;
        int columns = ComputeGroupColumns(width);
        if (columns != _groupColumns)
        {
            RefreshGroups();
            return;
        }
        double rowWidth = Math.Min(width, GroupGridMaxWidth);
        foreach (var row in _groupRows)
        {
            row.Width = rowWidth;
        }
    }

    private static int ComputeGroupColumns(double width)
    {
        if (width <= 0) return 2;
        int columns = (int)Math.Floor((width + GroupGap) / (GroupMinCardWidth + GroupGap));
        return Math.Clamp(columns, 1, GroupMaxColumns);
    }

    private FrameworkElement CreateGroupRow(TbagNode group, int depth)
    {
        var border = new Border
        {
            Background = ThemeBrush("GroupCardBg"),
            BorderBrush = ThemeBrush("GroupCardBorder"),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(8),
            Padding = new Thickness(12),
            Margin = new Thickness(depth * 12, 0, 0, 0),
            VerticalAlignment = VerticalAlignment.Stretch,
        };
        var content = new StackPanel { Spacing = 10 };

        var info = new StackPanel
        {
            Spacing = 6,
            VerticalAlignment = VerticalAlignment.Top,
        };
        var heading = new TextBlock
        {
            Text = group.Name,
            FontSize = 17,
            FontWeight = Microsoft.UI.Text.FontWeights.SemiBold,
            Foreground = ThemeBrush("TextPrimary"),
            TextWrapping = TextWrapping.Wrap,
        };
        info.Children.Add(heading);
        FrameworkElement preview = CreateGroupPreview(group, heading);
        preview.HorizontalAlignment = HorizontalAlignment.Center;
        content.Children.Add(preview);
        info.Children.Add(new TextBlock
        {
            Text = GroupCounts(group),
            FontSize = 12,
            Foreground = ThemeBrush("TextMuted"),
        });
        if (group.Children.Count > 0)
        {
            const int maxNames = 8;
            var list = new StackPanel { Spacing = 4, Margin = new Thickness(0, 2, 0, 0) };
            foreach (var child in group.Children.Take(maxNames))
            {
                var itemRow = new StackPanel
                {
                    Orientation = Orientation.Horizontal,
                    Spacing = 8,
                };
                itemRow.Children.Add(new Border
                {
                    Width = 6,
                    Height = 6,
                    CornerRadius = new CornerRadius(3),
                    Background = ThemeBrush("Dot"),
                    VerticalAlignment = VerticalAlignment.Center,
                });
                itemRow.Children.Add(new TextBlock
                {
                    Text = child.Kind == NodeKind.Group ? Strings.F("group_suffix", child.Name) : child.Name,
                    FontSize = 13,
                    Foreground = ThemeBrush("ItemText"),
                    TextTrimming = TextTrimming.CharacterEllipsis,
                    TextWrapping = TextWrapping.NoWrap,
                    MaxLines = 1,
                    MaxWidth = 420,
                });
                list.Children.Add(itemRow);
            }
            int rest = group.Children.Count - maxNames;
            if (rest > 0)
            {
                list.Children.Add(new TextBlock
                {
                    Text = Strings.F("more_items", rest),
                    FontSize = 12,
                    Foreground = ThemeBrush("TextFaint"),
                    Margin = new Thickness(14, 0, 0, 0),
                });
            }
            info.Children.Add(list);
        }
        info.Children.Add(new TextBlock
        {
            Text = Strings.T("preview_hint"),
            FontSize = 11,
            Foreground = ThemeBrush("TextFaint"),
            TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(0, 4, 0, 0),
        });

        content.Children.Add(info);
        border.Child = content;
        return border;
    }

    /// <summary>Draws the group as its real taskbar panel, scaled up: theme, title, icons and running dots.</summary>
    private FrameworkElement CreateGroupPreview(TbagNode group, TextBlock heading)
    {
        PanelTheme theme = _controller.CurrentTheme;
        bool showLabels = _controller.Settings.ShowLabels;
        IReadOnlyList<TbagNode> children = group.Children;
        int count = children.Count;
        Ui.PanelLayout layout = Ui.ComputePanelLayout(Math.Max(1, count));
        int cols = layout.Columns;
        int rows = count == 0 ? 1 : (int)Math.Ceiling(count / (double)cols);
        int visibleRows = Math.Min(rows, PreviewMaxRows);
        int visibleCount = Math.Min(count, cols * visibleRows);
        int hiddenCount = count - visibleCount;

        double gridWidth = cols * PreviewCell;
        double gridHeight = visibleRows * PreviewCell;
        // The preview must stay square, like the real panel: pick one side that fits both axes.
        double neededWidth = gridWidth + 2 * PreviewPadding;
        double neededHeight = PreviewHeaderHeight + gridHeight + 2 * PreviewPadding
            + (hiddenCount > 0 ? PreviewMoreHeight : 0);
        double width = Math.Max(PreviewMinSize, Math.Max(neededWidth, neededHeight));
        double height = width;

        var corners = new CornerRadius(_controller.Settings.SquareCorners ? 0 : 12);
        var card = new Grid
        {
            Width = width,
            Height = height,
            CornerRadius = corners,
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Center,
        };
        if (theme.Background.A < 255)
        {
            // The Settings window behind the preview is opaque, so the desktop cannot show
            // through here. A checkerboard shows that the panel background is see-through.
            var checker = new Canvas
            {
                Width = width,
                Height = height,
                HorizontalAlignment = HorizontalAlignment.Left,
                VerticalAlignment = VerticalAlignment.Top,
            };
            checker.Children.Add(new Border
            {
                Width = width,
                Height = height,
                Background = Ui.Brush(CheckerDark),
            });
            int checkerCols = (int)Math.Ceiling(width / CheckerSize);
            int checkerRows = (int)Math.Ceiling(height / CheckerSize);
            for (int r = 0; r < checkerRows; r++)
            {
                for (int c = 0; c < checkerCols; c++)
                {
                    if (((r + c) & 1) == 0) continue;
                    var square = new Border
                    {
                        Width = Math.Min(CheckerSize, width - c * CheckerSize),
                        Height = Math.Min(CheckerSize, height - r * CheckerSize),
                        Background = Ui.Brush(CheckerLight),
                    };
                    Canvas.SetLeft(square, c * CheckerSize);
                    Canvas.SetTop(square, r * CheckerSize);
                    checker.Children.Add(square);
                }
            }
            card.Children.Add(checker);
        }
        var cardSurface = new Border
        {
            Background = Ui.Brush(theme.Background),
            BorderBrush = Ui.Brush(theme.Border),
            BorderThickness = new Thickness(_controller.Settings.NoPanelBorder ? 0 : 1),
            CornerRadius = corners,
        };
        card.Children.Add(cardSurface);

        var content = new Grid
        {
            Margin = new Thickness(PreviewPadding, PreviewPadding, PreviewPadding, hiddenCount > 0 ? 8 : PreviewPadding),
        };
        content.RowDefinitions.Add(new RowDefinition { Height = new GridLength(PreviewHeaderHeight) });
        content.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        content.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

        var titleText = new TextBlock
        {
            Text = group.Name,
            FontSize = PreviewTitleFontSize,
            FontWeight = Microsoft.UI.Text.FontWeights.SemiBold,
            Foreground = Ui.Brush(theme.Foreground),
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            TextAlignment = TextAlignment.Center,
            TextTrimming = TextTrimming.CharacterEllipsis,
            TextWrapping = TextWrapping.NoWrap,
            MaxLines = 1,
            MaxWidth = Math.Max(60, width - 2 * PreviewPadding - 54),
        };
        var pencil = new FontIcon
        {
            Glyph = "\uE70F",
            FontSize = 11,
            Foreground = Ui.Brush(theme.Foreground),
            Opacity = 0.7,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(4, 0, 0, 0),
        };
        var titleRow = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            Background = Ui.Brush(Color.FromArgb(1, 0, 0, 0)),
            Padding = new Thickness(2, 1, 2, 1),
        };
        titleRow.Children.Add(titleText);
        titleRow.Children.Add(pencil);
        ToolTipService.SetToolTip(titleRow, Strings.T("click_to_rename"));
        Grid.SetRow(titleRow, 0);
        content.Children.Add(titleRow);

        var titleBox = new TextBox
        {
            Text = group.Name,
            FontSize = PreviewTitleFontSize,
            FontWeight = Microsoft.UI.Text.FontWeights.SemiBold,
            Foreground = Ui.Brush(theme.Foreground),
            Background = Ui.Brush(Color.FromArgb(0, 0, 0, 0)),
            BorderBrush = Ui.Brush(Color.FromArgb(0, 0, 0, 0)),
            BorderThickness = new Thickness(0),
            CornerRadius = new CornerRadius(0),
            Padding = new Thickness(4, 0, 4, 0),
            MinHeight = 0,
            Height = 24,
            HorizontalAlignment = HorizontalAlignment.Stretch,
            VerticalAlignment = VerticalAlignment.Center,
            TextAlignment = TextAlignment.Center,
            MaxLength = 32,
            PlaceholderText = Strings.T("group_name"),
            IsSpellCheckEnabled = false,
            Visibility = Visibility.Collapsed,
        };
        Grid.SetRow(titleBox, 0);
        content.Children.Add(titleBox);

        // Same borderless plus button as the real panel: add files, shortcuts or programs to this group.
        var addButton = new Button
        {
            Width = 26,
            Height = 26,
            MinWidth = 0,
            MinHeight = 0,
            CornerRadius = new CornerRadius(13),
            Padding = new Thickness(0),
            HorizontalAlignment = HorizontalAlignment.Right,
            VerticalAlignment = VerticalAlignment.Center,
            Background = Ui.Brush(Color.FromArgb(0, 0, 0, 0)),
            BorderThickness = new Thickness(0),
            Content = CreatePlusGlyph(Ui.Brush(theme.AddForeground)),
        };
        ToolTipService.SetToolTip(addButton, Strings.T("add_files"));
        AutomationProperties.SetName(addButton, Strings.T("add_files"));
        addButton.Click += (_, _) =>
        {
            _controller.AddFilesToGroup(group);
            RefreshGroups();
        };
        Grid.SetRow(addButton, 0);
        content.Children.Add(addButton);

        bool editing = false;
        void BeginEdit()
        {
            if (editing) return;
            editing = true;
            titleBox.Text = group.Name;
            titleRow.Visibility = Visibility.Collapsed;
            titleBox.Visibility = Visibility.Visible;
            DispatcherQueue.TryEnqueue(() =>
            {
                if (!editing) return;
                titleBox.Focus(FocusState.Programmatic);
                titleBox.SelectionStart = titleBox.Text.Length;
                titleBox.SelectionLength = 0;
            });
        }
        void CommitRename()
        {
            if (!editing) return;
            editing = false;
            string oldName = group.Name;
            string name = titleBox.Text.Trim();
            if (name.Length == 0) name = oldName;
            titleBox.Text = name;
            titleBox.Visibility = Visibility.Collapsed;
            titleRow.Visibility = Visibility.Visible;
            titleText.Text = name;
            if (name != oldName)
            {
                _controller.RenameGroup(group, name);
                heading.Text = name;
            }
        }
        void CancelRename()
        {
            if (!editing) return;
            editing = false;
            titleBox.Text = group.Name;
            titleBox.Visibility = Visibility.Collapsed;
            titleRow.Visibility = Visibility.Visible;
        }
        titleRow.Tapped += (_, e) =>
        {
            BeginEdit();
            e.Handled = true;
        };
        titleBox.KeyDown += (_, e) =>
        {
            if (e.Key == VirtualKey.Enter)
            {
                CommitRename();
                e.Handled = true;
            }
            else if (e.Key == VirtualKey.Escape)
            {
                CancelRename();
                e.Handled = true;
            }
        };
        titleBox.LostFocus += (_, _) =>
        {
            if (editing) CommitRename();
        };

        if (count == 0)
        {
            var empty = new TextBlock
            {
                Text = Strings.T("empty_group"),
                Foreground = Ui.Brush(theme.Foreground),
                Opacity = 0.6,
                FontSize = 12,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
            };
            Grid.SetRow(empty, 1);
            content.Children.Add(empty);
        }
        else
        {
            double scale = Root.XamlRoot?.RasterizationScale ?? 1.0;
            var body = new Grid
            {
                Width = gridWidth,
                Height = gridHeight,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
            };
            for (int c = 0; c < cols; c++)
            {
                body.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(PreviewCell) });
            }
            for (int r = 0; r < visibleRows; r++)
            {
                body.RowDefinitions.Add(new RowDefinition { Height = new GridLength(PreviewCell) });
            }

            for (int i = 0; i < visibleCount; i++)
            {
                TbagNode child = children[i];
                var tile = new Grid
                {
                    Width = PreviewCell,
                    Height = PreviewCell,
                    Background = Ui.Brush(Color.FromArgb(1, 0, 0, 0)),
                };
                double previewIconSize = showLabels ? 36 : PreviewIconSize;
                var iconHost = new Grid
                {
                    Width = previewIconSize,
                    Height = previewIconSize,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center,
                    Margin = showLabels ? new Thickness(0) : new Thickness(0, -3, 0, 3),
                };
                iconHost.Children.Add(ItemVisualFactory.CreateNodeIcon(child, previewIconSize, _controller.Icons, scale));
                if (showLabels)
                {
                    var stack = new StackPanel
                    {
                        Orientation = Orientation.Vertical,
                        Spacing = 2,
                        HorizontalAlignment = HorizontalAlignment.Center,
                        VerticalAlignment = VerticalAlignment.Center,
                        Margin = new Thickness(0, 0, 0, 4),
                    };
                    stack.Children.Add(iconHost);
                    stack.Children.Add(new TextBlock
                    {
                        Text = child.Name,
                        FontSize = 10.5,
                        Foreground = Ui.Brush(theme.Foreground),
                        HorizontalAlignment = HorizontalAlignment.Center,
                        TextAlignment = TextAlignment.Center,
                        TextTrimming = TextTrimming.CharacterEllipsis,
                        TextWrapping = TextWrapping.Wrap,
                        MaxLines = 2,
                        MaxWidth = PreviewCell - 4,
                    });
                    tile.Children.Add(stack);
                }
                else
                {
                    tile.Children.Add(iconHost);
                }

                if (child.IsRunning())
                {
                    tile.Children.Add(new Border
                    {
                        Width = 18,
                        Height = 3,
                        CornerRadius = new CornerRadius(1.5),
                        Background = Ui.Brush(theme.RunningDot),
                        HorizontalAlignment = HorizontalAlignment.Center,
                        VerticalAlignment = VerticalAlignment.Bottom,
                        Margin = new Thickness(0, 0, 0, 5),
                    });
                }

                if (child.Kind == NodeKind.App)
                {
                    ToolTipService.SetToolTip(tile, Strings.T("right_click_remove"));
                    tile.RightTapped += (_, e) =>
                    {
                        var flyout = new MenuFlyout();
                        var remove = new MenuFlyoutItem { Text = Strings.T("remove_from_group") };
                        remove.Click += (_, _) =>
                        {
                            _controller.RemoveFromGroup(child);
                            RefreshGroups();
                        };
                        flyout.Items.Add(remove);
                        var ungroupAll = new MenuFlyoutItem { Text = Strings.T("ungroup_all") };
                        ungroupAll.Click += (_, _) =>
                        {
                            _controller.UngroupNode(group);
                            RefreshGroups();
                        };
                        flyout.Items.Add(ungroupAll);
                        try
                        {
                            flyout.ShowAt(tile, new FlyoutShowOptions { Position = e.GetPosition(tile) });
                        }
                        catch (Exception ex)
                        {
                            Log.Error("Could not open the group app menu.", ex);
                        }
                        e.Handled = true;
                    };
                }

                Grid.SetRow(tile, i / cols);
                Grid.SetColumn(tile, i % cols);
                body.Children.Add(tile);
            }

            Grid.SetRow(body, 1);
            content.Children.Add(body);

            if (hiddenCount > 0)
            {
                var more = new TextBlock
                {
                    Text = Strings.F("more_items", hiddenCount),
                    FontSize = 11,
                    Foreground = Ui.Brush(theme.Foreground),
                    Opacity = 0.65,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center,
                };
                Grid.SetRow(more, 2);
                content.Children.Add(more);
            }
        }

        cardSurface.Child = content;
        return card;
    }

    /// <summary>A crisp vector plus with rounded ends, matching the plus in the group panel header.</summary>
    private static XamlPath CreatePlusGlyph(Brush stroke)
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
            Stroke = stroke,
            StrokeThickness = 1.5,
            StrokeStartLineCap = PenLineCap.Round,
            StrokeEndLineCap = PenLineCap.Round,
            StrokeLineJoin = PenLineJoin.Round,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
        };
    }

    private static string GroupCounts(TbagNode group)
    {
        int apps = group.AppCount();
        int subgroups = group.Children.Count(c => c.Kind == NodeKind.Group);
        var counts = new List<string>();
        if (apps > 0) counts.Add(apps == 1 ? Strings.T("app_one") : Strings.F("apps_many", apps));
        if (subgroups > 0) counts.Add(subgroups == 1 ? Strings.T("subgroup_one") : Strings.F("subgroups_many", subgroups));
        return counts.Count == 0 ? Strings.T("empty_group") : string.Join(" · ", counts);
    }

    private void OnThemeHeaderTapped(object sender, TappedRoutedEventArgs e)
    {
        bool expand = ThemeContent.Visibility != Visibility.Visible;
        ThemeContent.Visibility = expand ? Visibility.Visible : Visibility.Collapsed;
        ThemeChevron.Glyph = expand ? "\uE70D" : "\uE76C";
    }

    private void OnOrganizeHeaderTapped(object sender, TappedRoutedEventArgs e)
    {
        bool expand = OrganizeContent.Visibility != Visibility.Visible;
        OrganizeContent.Visibility = expand ? Visibility.Visible : Visibility.Collapsed;
        OrganizeChevron.Glyph = expand ? "\uE70D" : "\uE76C";
    }

    private void OnUpdatesHeaderTapped(object sender, TappedRoutedEventArgs e)
    {
        bool expand = UpdatesContent.Visibility != Visibility.Visible;
        UpdatesContent.Visibility = expand ? Visibility.Visible : Visibility.Collapsed;
        UpdatesChevron.Glyph = expand ? "\uE70D" : "\uE76C";
    }

    private async void OnDonateClicked(object sender, RoutedEventArgs e)
    {
        try
        {
            await Launcher.LaunchUriAsync(new Uri("https://ko-fi.com/javi8"));
        }
        catch (Exception ex)
        {
            Log.Error("Could not open the Ko-fi page.", ex);
        }
    }

    private UpdateInfo? _availableUpdate;

    private async void OnCheckUpdatesClicked(object sender, RoutedEventArgs e)
    {
        CheckUpdatesButton.IsEnabled = false;
        InstallUpdateButton.Visibility = Visibility.Collapsed;
        _availableUpdate = null;
        UpdateStatusText.Text = Strings.T("checking_updates");
        UpdateStatusText.Visibility = Visibility.Visible;
        try
        {
            UpdateInfo info = await UpdateService.CheckForUpdatesAsync();
            UpdateStatusText.Text = info.Message;
            Log.Info($"Update check: {info.Message}");
            if (info.Available)
            {
                _availableUpdate = info;
                InstallUpdateButton.Content = Strings.F("update_install_version", info.LatestVersion);
                InstallUpdateButton.Visibility = Visibility.Visible;
            }
        }
        finally
        {
            CheckUpdatesButton.IsEnabled = true;
        }
    }

    private async void OnInstallUpdateClicked(object sender, RoutedEventArgs e)
    {
        if (_availableUpdate is not { Available: true } update) return;
        CheckUpdatesButton.IsEnabled = false;
        InstallUpdateButton.IsEnabled = false;
        UpdateStatusText.Text = Strings.F("update_downloading_pct", 0);
        UpdateStatusText.Visibility = Visibility.Visible;
        try
        {
            var progress = new Progress<int>(pct =>
                UpdateStatusText.Text = Strings.F("update_downloading_pct", pct));
            string path = await UpdateService.DownloadInstallerAsync(update.DownloadUrl, update.LatestVersion, progress);
            UpdateStatusText.Text = Strings.T("update_installing");
            Log.Info($"Starting the installer for version {update.LatestVersion}.");
            UpdateService.StartInstaller(path);
        }
        catch (Exception ex)
        {
            Log.Error("Could not start the update.", ex);
            UpdateStatusText.Text = Strings.T("update_install_failed");
            CheckUpdatesButton.IsEnabled = true;
            InstallUpdateButton.IsEnabled = true;
        }
    }

    private void OnCornersSelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_loading) return;
        int index = CornersOptions.SelectedIndex;
        // RadioButtons reports -1 while the old item is being deselected.
        if (index < 0 || index > 2) return;
        if (index == 2)
        {
            // Keep the last rounded or straight corner shape while the border is off.
            if (_controller.Settings.NoPanelBorder) return;
            _controller.Settings.NoPanelBorder = true;
        }
        else
        {
            bool square = index == 1;
            if (_controller.Settings.SquareCorners == square && !_controller.Settings.NoPanelBorder) return;
            _controller.Settings.SquareCorners = square;
            _controller.Settings.NoPanelBorder = false;
        }
        _controller.ApplySettings();
        RefreshGroups();
        string label = index == 2 ? "No border" : index == 1 ? "Straight" : "Rounded";
        Log.Info($"Panel corners set to {label}.");
    }

    private void OnThemeSelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_loading) return;
        int index = ThemeOptions.SelectedIndex;
        if (index < 0 || index >= ThemeOptionModes.Length) return;

        var mode = ThemeOptionModes[index];
        CustomColorPanel.Visibility = mode == PanelThemeMode.Custom ? Visibility.Visible : Visibility.Collapsed;
        if (_controller.Settings.PanelTheme == mode) return;
        _controller.Settings.PanelTheme = mode;
        _controller.ApplySettings();
        RefreshGroups();
        Log.Info($"Panel theme set to {mode}.");
    }

    private void OnCustomColorChanged(ColorPicker sender, ColorChangedEventArgs args)
    {
        UpdateRgbBoxes(args.NewColor);
        if (_loading || _controller.Settings.PanelTheme != PanelThemeMode.Custom) return;
        string hex = ThemeManager.ToHex(args.NewColor);
        if (string.Equals(hex, _controller.Settings.CustomPanelColor, StringComparison.OrdinalIgnoreCase)) return;
        _controller.Settings.CustomPanelColor = hex;
        _controller.ApplySettings();
        RefreshGroups();
    }

    private void UpdateRgbBoxes(Color color)
    {
        _updatingRgb = true;
        CustomRedBox.Text = color.R.ToString();
        CustomGreenBox.Text = color.G.ToString();
        CustomBlueBox.Text = color.B.ToString();
        _updatingRgb = false;
    }

    private void OnRgbTextChanged(object sender, TextChangedEventArgs e)
    {
        if (_loading || _updatingRgb) return;
        if (_controller.Settings.PanelTheme != PanelThemeMode.Custom) return;
        if (!byte.TryParse(CustomRedBox.Text.Trim(), out byte r)) return;
        if (!byte.TryParse(CustomGreenBox.Text.Trim(), out byte g)) return;
        if (!byte.TryParse(CustomBlueBox.Text.Trim(), out byte b)) return;
        byte a = CustomColorPicker.Color.A;
        var color = Color.FromArgb(a, r, g, b);
        if (CustomColorPicker.Color.Equals(color)) return;
        _updatingRgb = true;
        CustomColorPicker.Color = color;
        _updatingRgb = false;
    }

    private void OnHoverToggled(object sender, RoutedEventArgs e)
    {
        HoverStateText.Text = HoverOpensToggle.IsOn ? Strings.T("on") : Strings.T("off");
        if (_loading) return;
        bool enable = HoverOpensToggle.IsOn;
        if (_controller.Settings.HoverOpensGroups == enable) return;
        _controller.Settings.HoverOpensGroups = enable;
        _controller.ApplySettings();
        Log.Info($"Group hover {(enable ? "enabled" : "disabled")}.");
    }

    private void OnLabelsToggled(object sender, RoutedEventArgs e)
    {
        LabelsStateText.Text = LabelsToggle.IsOn ? Strings.T("on") : Strings.T("off");
        if (_loading) return;
        bool enable = LabelsToggle.IsOn;
        if (_controller.Settings.ShowLabels == enable) return;
        _controller.Settings.ShowLabels = enable;
        _controller.ApplySettings();
        RefreshGroups();
        Log.Info($"Group labels {(enable ? "enabled" : "disabled")}.");
    }

    private void OnStartupToggled(object sender, RoutedEventArgs e)
    {
        StartupStateText.Text = StartupToggle.IsOn ? Strings.T("on") : Strings.T("off");
        if (_loading) return;
        bool enable = StartupToggle.IsOn;
        if (!StartupManager.SetEnabled(enable))
        {
            _loading = true;
            StartupToggle.IsOn = StartupManager.IsEnabled();
            _loading = false;
            return;
        }
        Log.Info($"Start with Windows {(enable ? "enabled" : "disabled")} from settings.");
    }
}
