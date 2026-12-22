using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Windows.UI;

namespace TBAG;

/// <summary>One icon cell: hover background, app/group icon, running dot and drop highlight.</summary>
public sealed class TileVisual
{
    public required TbagNode Node { get; init; }
    public required Grid Root { get; init; }
    public required Border HoverBg { get; init; }
    public required Border DropRing { get; init; }
    public required Grid IconHost { get; init; }
    public required Border RunningDot { get; init; }
    public TextBlock? Label { get; init; }

    public void SetHover(bool on) => HoverBg.Opacity = on ? 1 : 0;
    public void SetDropTarget(bool on) => DropRing.Visibility = on ? Visibility.Visible : Visibility.Collapsed;

    public void ApplyTheme(PanelTheme theme)
    {
        HoverBg.Background = Ui.Brush(theme.Hover);
        RunningDot.Background = Ui.Brush(theme.RunningDot);
        DropRing.BorderBrush = Ui.Brush(theme.DropRing);
        if (Label is not null) Label.Foreground = Ui.Brush(theme.Foreground);
    }
}

public static class Ui
{
    public const double DockItemWidth = 44;
    public const double DockItemHeight = 48;
    // The real Windows 11 taskbar draws app icons at 24px; matching that size keeps the strip crisp.
    public const double DockIconSize = 24;

    public const double PanelCell = 56;
    public const double PanelIconSize = 40;
    public const double PanelLabelCellWidth = 80;
    public const double PanelLabelCellHeight = 80;
    public const double PanelLabelIconSize = 34;
    public const double PanelLabelFontSize = 10;
    public const double PanelPadding = 18;
    public const double PanelHeaderHeight = 28;
    public const double PanelTitleFontSize = 13;
    public const double PanelMinSize = 204;
    public const double PanelShadowMargin = 12;
    public const int PanelColumns = 3;
    public const int PanelMaxVisibleRows = 6;

    public static readonly Color HoverColor = Color.FromArgb(0x1C, 0xFF, 0xFF, 0xFF);
    public static readonly Color RunningDotColor = Color.FromArgb(0xF2, 0xE6, 0xE6, 0xE6);
    public static readonly Color DropRingColor = Color.FromArgb(0xFF, 0xFF, 0xFF, 0xFF);

    public static SolidColorBrush Brush(Color color) => new(color);

    public sealed record PanelLayout(int Columns, int Rows, int VisibleRows, double Width, double Height,
        double OriginX, double OriginY, bool NeedsScroll, double ContentWidth, double ContentHeight,
        double CellWidth, double CellHeight, double IconSize);

    public static PanelLayout ComputePanelLayout(int childCount, bool showLabels = false)
    {
        int n = Math.Max(1, childCount);
        int cols = n switch
        {
            1 => 1,
            2 => 2,
            4 => 2,
            _ => PanelColumns,
        };
        int rows = (int)Math.Ceiling(n / (double)cols);
        int visibleRows = Math.Min(rows, PanelMaxVisibleRows);
        bool scroll = rows > PanelMaxVisibleRows;

        double cellWidth = showLabels ? PanelLabelCellWidth : PanelCell;
        double cellHeight = showLabels ? PanelLabelCellHeight : PanelCell;
        double iconSize = showLabels ? PanelLabelIconSize : PanelIconSize;
        // Keep the panel square: one side length must fit both the columns and the rows.
        double widthNeeded = cols * cellWidth + 2 * PanelPadding;
        double heightNeeded = PanelHeaderHeight + visibleRows * cellHeight + 2 * PanelPadding;
        double width = Math.Max(PanelMinSize, Math.Max(widthNeeded, heightNeeded));
        double height = width;
        double contentWidth = cols * cellWidth;
        double contentHeight = rows * cellHeight;

        // The title occupies a fixed row at the top; the icon grid is centered in the body below it.
        double bodyHeight = height - 2 * PanelPadding - PanelHeaderHeight;
        double originX = (width - cols * cellWidth) / 2.0;
        double originY = PanelPadding + PanelHeaderHeight + (scroll ? 0 : (bodyHeight - rows * cellHeight) / 2.0);
        return new PanelLayout(cols, rows, visibleRows, width, height, originX, originY, scroll,
            contentWidth, contentHeight, cellWidth, cellHeight, iconSize);
    }
}

public static class ItemVisualFactory
{
    private static readonly (byte R, byte G, byte B)[] PlaceholderPalette =
    {
        (0x4C, 0x8D, 0xF6), (0x8B, 0x5C, 0xF6), (0xEC, 0x48, 0x99), (0xF9, 0x73, 0x16),
        (0x10, 0xB9, 0x81), (0x06, 0xB6, 0xD4), (0xEF, 0x44, 0x44), (0xEA, 0xB3, 0x08),
    };

    public static TileVisual Create(TbagNode node, double cellWidth, double cellHeight, double iconSize,
        double dotBottomMargin, IconService icons, bool isDock, double scale = 1.0, bool showLabel = false)
    {
        var hoverBg = new Border
        {
            Width = cellWidth - (isDock ? 4 : 6),
            Height = cellHeight - (isDock ? 4 : 6),
            CornerRadius = new CornerRadius(isDock ? 5 : 7),
            Background = Ui.Brush(Ui.HoverColor),
            Opacity = 0,
            IsHitTestVisible = false,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
        };

        var iconHost = new Grid
        {
            Width = iconSize,
            Height = iconSize,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(0, -3, 0, 3),
            IsHitTestVisible = false,
        };
        iconHost.Children.Add(CreateNodeIcon(node, iconSize, icons, scale));

        TextBlock? label = null;
        FrameworkElement content = iconHost;
        if (showLabel)
        {
            iconHost.Margin = new Thickness(0);
            label = new TextBlock
            {
                Text = node.Name,
                FontSize = Ui.PanelLabelFontSize,
                Foreground = Ui.Brush(Color.FromArgb(0xE6, 0xFF, 0xFF, 0xFF)),
                HorizontalAlignment = HorizontalAlignment.Center,
                TextAlignment = TextAlignment.Center,
                TextTrimming = TextTrimming.CharacterEllipsis,
                TextWrapping = TextWrapping.Wrap,
                MaxLines = 2,
                MaxWidth = cellWidth - 4,
                IsHitTestVisible = false,
            };
            var stack = new StackPanel
            {
                Orientation = Orientation.Vertical,
                Spacing = 2,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 0, 0, 4),
                IsHitTestVisible = false,
            };
            stack.Children.Add(iconHost);
            stack.Children.Add(label);
            content = stack;
        }

        var dot = new Border
        {
            Width = isDock ? 14 : 16,
            Height = 3,
            CornerRadius = new CornerRadius(1.5),
            Background = Ui.Brush(Ui.RunningDotColor),
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Bottom,
            Margin = new Thickness(0, 0, 0, dotBottomMargin),
            Visibility = node.IsRunning() ? Visibility.Visible : Visibility.Collapsed,
            IsHitTestVisible = false,
        };

        var ring = new Border
        {
            Width = cellWidth - 2,
            Height = cellHeight - 2,
            CornerRadius = new CornerRadius(isDock ? 7 : 9),
            BorderBrush = Ui.Brush(Ui.DropRingColor),
            BorderThickness = new Thickness(2),
            Visibility = Visibility.Collapsed,
            IsHitTestVisible = false,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
        };

        var root = new Grid
        {
            Width = cellWidth,
            Height = cellHeight,
            Background = Ui.Brush(Color.FromArgb(1, 0, 0, 0)),
        };
        root.Children.Add(hoverBg);
        root.Children.Add(content);
        root.Children.Add(dot);
        root.Children.Add(ring);

        var tile = new TileVisual
        {
            Node = node,
            Root = root,
            HoverBg = hoverBg,
            DropRing = ring,
            IconHost = iconHost,
            RunningDot = dot,
            Label = label,
        };

        root.PointerEntered += (_, _) => tile.SetHover(true);
        root.PointerExited += (_, _) => tile.SetHover(false);
        return tile;
    }

    /// <summary>Creates a single app icon, or a small composite icon for a group.</summary>
    public static FrameworkElement CreateNodeIcon(TbagNode node, double size, IconService icons, double scale = 1.0)
    {
        if (node.Kind == NodeKind.App && node.App is not null)
        {
            return CreateAppIcon(node.App, size, icons, scale);
        }

        var apps = node.FirstApps(4).ToList();
        if (apps.Count == 0)
        {
            return CreatePlaceholder(node.Name.Length > 0 ? node.Name : "?", size, node.Id);
        }
        if (apps.Count == 1)
        {
            return CreateAppIcon(apps[0], size, icons, scale);
        }

        double gap = 2;
        double small = Math.Floor((size - gap) / 2.0);
        double total = small * 2 + gap;

        if (apps.Count == 2)
        {
            var row = new Grid
            {
                Width = total,
                Height = small,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                ColumnSpacing = gap,
            };
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(small) });
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(small) });
            for (int i = 0; i < 2; i++)
            {
                var child = CreateAppIcon(apps[i], small, icons, scale);
                Grid.SetColumn(child, i);
                row.Children.Add(child);
            }
            return row;
        }

        var grid = new Grid
        {
            Width = total,
            Height = total,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            RowSpacing = gap,
            ColumnSpacing = gap,
        };
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(small) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(small) });
        grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(small) });
        grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(small) });
        for (int i = 0; i < apps.Count && i < 4; i++)
        {
            var child = CreateAppIcon(apps[i], small, icons, scale);
            Grid.SetRow(child, i / 2);
            Grid.SetColumn(child, i % 2);
            grid.Children.Add(child);
        }
        return grid;
    }

    private static FrameworkElement CreateAppIcon(AppInfo app, double size, IconService icons, double scale)
    {
        var holder = new Grid
        {
            Width = size,
            Height = size,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
        };

        FrameworkElement placeholder = CreatePlaceholder(app.Name, size, app.Key);
        holder.Children.Add(placeholder);

        if (!string.IsNullOrWhiteSpace(app.IconSource))
        {
            var image = new Image
            {
                Width = size,
                Height = size,
                Stretch = Stretch.Uniform,
                Opacity = 0,
            };
            holder.Children.Add(image);
            int pixelSize = (int)Math.Round(size * (scale <= 0 ? 1.0 : scale));
            _ = LoadImageAsync(app, image, placeholder, icons, pixelSize);
        }
        return holder;
    }

    private static async Task LoadImageAsync(AppInfo app, Image image, FrameworkElement placeholder, IconService icons, int pixelSize)
    {
        try
        {
            var bitmap = await icons.GetImageAsync(app, pixelSize);
            if (bitmap is null) return;
            image.Source = bitmap;
            image.Opacity = 1;
            placeholder.Visibility = Visibility.Collapsed;
        }
        catch
        {
            // The letter tile stays visible if an icon cannot be loaded.
        }
    }

    private static FrameworkElement CreatePlaceholder(string name, double size, string key)
    {
        string letter = "";
        foreach (char ch in name)
        {
            if (char.IsLetterOrDigit(ch))
            {
                letter = char.ToUpperInvariant(ch).ToString();
                break;
            }
        }
        if (letter.Length == 0) letter = "?";

        int hash = 17;
        unchecked
        {
            foreach (char ch in key ?? "") hash = hash * 31 + ch;
        }
        var color = PlaceholderPalette[(hash & 0x7FFFFFFF) % PlaceholderPalette.Length];
        double radius = Math.Max(3, Math.Round(size * 0.23));

        return new Border
        {
            Width = size,
            Height = size,
            CornerRadius = new CornerRadius(radius),
            Background = Ui.Brush(Color.FromArgb(255, color.R, color.G, color.B)),
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            Child = new TextBlock
            {
                Text = letter,
                Foreground = Ui.Brush(Color.FromArgb(255, 255, 255, 255)),
                FontSize = Math.Max(8, size * 0.42),
                FontWeight = Microsoft.UI.Text.FontWeights.SemiBold,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                TextAlignment = TextAlignment.Center,
            },
        };
    }
}
