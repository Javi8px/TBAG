using System.Globalization;
using Microsoft.Win32;
using Windows.UI;

namespace TBAG;

/// <summary>How group panels get their background colour.</summary>
public enum PanelThemeMode
{
    Taskbar = 0,
    System = 1,
    Light = 2,
    Dark = 3,
    Transparent = 4,
    Custom = 5,
    SystemTray = 6,
}

/// <summary>User settings stored in %LOCALAPPDATA%\TBAG\settings.json.</summary>
public sealed class TbagSettings
{
    public PanelThemeMode PanelTheme { get; set; } = PanelThemeMode.Taskbar;
    public string CustomPanelColor { get; set; } = "#F2242424";
    /// <summary>When false, hovering a group shows its name as a tooltip instead of opening it.</summary>
    public bool HoverOpensGroups { get; set; } = true;
    /// <summary>When true, app names show under icons inside group panels. When false, hover shows the name.</summary>
    public bool ShowLabels { get; set; } = true;
    /// <summary>When true, group panels have straight corners instead of rounded ones.</summary>
    public bool SquareCorners { get; set; }
    /// <summary>When true, group panels have no outline around the card.</summary>
    public bool NoPanelBorder { get; set; }
}

/// <summary>Resolved colours for one panel theme.</summary>
public sealed record PanelTheme(
    Color Background,
    Color Foreground,
    Color Hover,
    Color RunningDot,
    Color Border,
    Color TitleBoxBackground,
    Color TitleBoxBorder,
    Color AddBackground,
    Color AddBorder,
    Color AddForeground,
    Color DropRing,
    bool IsLight);

public static class ThemeManager
{
    public static readonly Color DefaultTaskbarColor = Color.FromArgb(255, 28, 28, 28);

    private static Windows.UI.ViewManagement.UISettings? _uiSettings;

    public static bool IsSystemLightTheme()
    {
        try
        {
            var ui = _uiSettings ??= new Windows.UI.ViewManagement.UISettings();
            Color background = ui.GetColorValue(Windows.UI.ViewManagement.UIColorType.Background);
            return background.R + background.G + background.B > 382;
        }
        catch (Exception ex)
        {
            Log.Error("Could not read the Windows theme from UI settings.", ex);
        }
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize");
            object? value = key?.GetValue("AppsUseLightTheme");
            if (value is int light) return light != 0;
            if (value is long longLight) return longLight != 0;
            if (value is uint uintLight) return uintLight != 0;
            return false;
        }
        catch (Exception ex)
        {
            Log.Error("Could not read the Windows theme.", ex);
            return false;
        }
    }

    public static PanelTheme Resolve(TbagSettings settings, Color taskbarColor, bool systemLight, Color systemTrayColor)
    {
        switch (settings.PanelTheme)
        {
            case PanelThemeMode.SystemTray:
            {
                Color background = Color.FromArgb(0xF2, systemTrayColor.R, systemTrayColor.G, systemTrayColor.B);
                return Luminance(systemTrayColor) > 150 ? BuildLight(background) : BuildDark(background);
            }
            case PanelThemeMode.System:
                return systemLight ? BuildLight(LightBackground()) : BuildDark(DarkBackground());
            case PanelThemeMode.Light:
                return BuildLight(LightBackground());
            case PanelThemeMode.Dark:
                return BuildDark(DarkBackground());
            case PanelThemeMode.Transparent:
                // A translucent dark glass tint; the desktop stays visible through the panel.
                return BuildDark(Color.FromArgb(0x4D, 0x18, 0x18, 0x18), Color.FromArgb(0x4D, 0xFF, 0xFF, 0xFF));
            case PanelThemeMode.Custom:
            {
                Color custom = ParseColor(settings.CustomPanelColor, DarkBackground());
                return Luminance(custom) > 150 ? BuildLight(custom) : BuildDark(custom);
            }
            case PanelThemeMode.Taskbar:
            default:
            {
                Color background = Color.FromArgb(0xF2, taskbarColor.R, taskbarColor.G, taskbarColor.B);
                return Luminance(taskbarColor) > 150 ? BuildLight(background) : BuildDark(background);
            }
        }
    }

    public static Color ParseColor(string? text, Color fallback)
    {
        if (string.IsNullOrWhiteSpace(text)) return fallback;
        string value = text.Trim().TrimStart('#');
        try
        {
            if (value.Length == 6)
            {
                uint rgb = uint.Parse(value, NumberStyles.HexNumber, CultureInfo.InvariantCulture);
                return Color.FromArgb(0xFF, (byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb);
            }
            if (value.Length == 8)
            {
                uint argb = uint.Parse(value, NumberStyles.HexNumber, CultureInfo.InvariantCulture);
                return Color.FromArgb((byte)(argb >> 24), (byte)(argb >> 16), (byte)(argb >> 8), (byte)argb);
            }
        }
        catch
        {
            // Malformed colours fall back to the caller's default.
        }
        return fallback;
    }

    public static string ToHex(Color color)
        => $"#{color.A:X2}{color.R:X2}{color.G:X2}{color.B:X2}";

    private static Color LightBackground() => Color.FromArgb(0xF2, 0xF3, 0xF3, 0xF3);
    private static Color DarkBackground() => Color.FromArgb(0xF2, 0x24, 0x24, 0x24);

    private static double Luminance(Color color)
        => 0.299 * color.R + 0.587 * color.G + 0.114 * color.B;

    private static PanelTheme BuildLight(Color background, Color? border = null) => new(
        Background: background,
        Foreground: Color.FromArgb(0xFF, 0x1A, 0x1A, 0x1A),
        Hover: Color.FromArgb(0x14, 0x00, 0x00, 0x00),
        RunningDot: Color.FromArgb(0xE6, 0x1A, 0x1A, 0x1A),
        Border: border ?? Color.FromArgb(0x26, 0x00, 0x00, 0x00),
        TitleBoxBackground: Color.FromArgb(0x14, 0x00, 0x00, 0x00),
        TitleBoxBorder: Color.FromArgb(0x4D, 0x00, 0x00, 0x00),
        AddBackground: Color.FromArgb(0x1A, 0x00, 0x00, 0x00),
        AddBorder: Color.FromArgb(0x40, 0x00, 0x00, 0x00),
        AddForeground: Color.FromArgb(0xE6, 0x1A, 0x1A, 0x1A),
        DropRing: Color.FromArgb(0xFF, 0x1A, 0x1A, 0x1A),
        IsLight: true);

    private static PanelTheme BuildDark(Color background, Color? border = null) => new(
        Background: background,
        Foreground: Color.FromArgb(0xFF, 0xF2, 0xF2, 0xF2),
        Hover: Color.FromArgb(0x1C, 0xFF, 0xFF, 0xFF),
        RunningDot: Color.FromArgb(0xF2, 0xE6, 0xE6, 0xE6),
        Border: border ?? Color.FromArgb(0x33, 0xFF, 0xFF, 0xFF),
        TitleBoxBackground: Color.FromArgb(0x22, 0xFF, 0xFF, 0xFF),
        TitleBoxBorder: Color.FromArgb(0x66, 0xFF, 0xFF, 0xFF),
        AddBackground: Color.FromArgb(0x18, 0xFF, 0xFF, 0xFF),
        AddBorder: Color.FromArgb(0x40, 0xFF, 0xFF, 0xFF),
        AddForeground: Color.FromArgb(0xE6, 0xFF, 0xFF, 0xFF),
        DropRing: Color.FromArgb(0xFF, 0xFF, 0xFF, 0xFF),
        IsLight: false);
}
