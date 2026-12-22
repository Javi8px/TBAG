using System.Diagnostics;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;

namespace TBAG;

public sealed class TaskbarButtonInfo
{
    public string RawName { get; init; } = "";
    public string AutomationId { get; init; } = "";
    public string AppId { get; init; } = "";
    public Native.RECT Rect { get; init; }
}

public sealed class TaskbarScanResult
{
    public bool Success { get; init; }
    public Native.RECT TaskbarRect { get; init; }
    public List<TaskbarButtonInfo> Buttons { get; init; } = new();
    public List<AppInfo> Apps { get; init; } = new();
    /// <summary>Screen rectangle of the real taskbar button for each live app key.</summary>
    public Dictionary<string, Native.RECT> ButtonRects { get; init; } = new(StringComparer.OrdinalIgnoreCase);
    public string StructuralSignature { get; init; } = "";
    public string VisualSignature { get; init; } = "";
    public int FirstButtonLeft { get; init; }
    public int LastButtonRight { get; init; }
}

/// <summary>
/// Reads the real Windows 11 taskbar buttons (order, names, AppIDs, positions) through UI Automation
/// and turns each one into an AppInfo with a launch target and an icon source.
/// </summary>
public static class TaskbarService
{
    private const string TaskbarButtonClass = "Taskbar.TaskListButtonAutomationPeer";
    private const int UIA_ButtonControlTypeId = 50000;

    private sealed record PinnedShortcut(string Name, string FilePath, string Norm);

    private static readonly Dictionary<string, Environment.SpecialFolder> KnownFolderIds = new(StringComparer.OrdinalIgnoreCase)
    {
        ["{6D809377-6AF0-444B-8957-A3773F02200E}"] = Environment.SpecialFolder.ProgramFiles,
        ["{7C5A40EF-A0FB-4BFC-874A-C0F2E0B9FA8E}"] = Environment.SpecialFolder.ProgramFilesX86,
        ["{F38BF404-1D43-42F2-9305-67DE0B28FC23}"] = Environment.SpecialFolder.Windows,
        ["{1AC14E77-02E7-4E5D-B744-2EB1AE5198B7}"] = Environment.SpecialFolder.System,
        ["{D65231B0-B2F1-4857-A4CE-A8E7C6EA7D27}"] = Environment.SpecialFolder.SystemX86,
    };

    private static readonly string[] PinnedSuffixTokens =
    {
        "vastgemaakt", "pinned", "angeheftet", "épinglé", "epingle", "anclado", "fissato", "fixado",
        "прикреплено", "прикріплено", "pinne", "fastgjort", "fäst", "fast", "fijado", "pinelty",
        "pinnt", "fastnålet", "fastnaglet", " przypięty", "przypiety",
    };

    private static readonly string[] RunningMarkers =
    {
        "active window", "active windows", "actief venster", "actieve vensters", "aktives fenster",
        "aktive fenster", "fenêtre active", "fenêtre active", "ventana activa", "ventanas activas",
        "finestra attiva", "finestre attive", "janela ativa", "janelas ativas", "okno aktywne",
        "aktywne okna", "активное окно", "активных окна", "активне вікно", "aktiva fönster",
        "aktive vinduer", "aktiva fönster", "aktiivinen ikkuna",
    };

    public static string NormalizeAscii(string? value)
    {
        if (string.IsNullOrEmpty(value)) return "";
        var sb = new StringBuilder(value.Length);
        foreach (char ch in value)
        {
            if (ch is >= 'a' and <= 'z' or >= '0' and <= '9') sb.Append(ch);
            else if (ch is >= 'A' and <= 'Z') sb.Append((char)(ch + 32));
        }
        return sb.ToString();
    }

    public static string NormalizeForCompare(string? value)
    {
        if (string.IsNullOrEmpty(value)) return "";
        string formD = value.Normalize(NormalizationForm.FormD);
        var sb = new StringBuilder(formD.Length);
        foreach (char ch in formD)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(ch) == UnicodeCategory.NonSpacingMark) continue;
            char lower = char.ToLowerInvariant(ch);
            if (lower is >= 'a' and <= 'z' or >= '0' and <= '9') sb.Append(lower);
            else if (ch is >= 'а' and <= 'я' or >= 'А' and <= 'Я') sb.Append(lower);
        }
        return sb.ToString();
    }

    /// <summary>Scans the primary taskbar. Runs on a worker thread because it makes cross-process UIA calls.</summary>
    public static TaskbarScanResult Scan()
    {
        var result = new TaskbarScanResult { Success = false };
        IntPtr tray = Native.FindWindow("Shell_TrayWnd", null);
        if (tray == IntPtr.Zero || !Native.GetWindowRect(tray, out var trayRect) || trayRect.Width <= 0 || trayRect.Height <= 0)
        {
            return result;
        }

        var buttons = new List<TaskbarButtonInfo>();
        Native.IUIAutomation? uia = null;
        Native.IUIAutomationCondition? all = null;
        Native.IUIAutomationElement? root = null;
        Native.IUIAutomationElementArray? elements = null;
        try
        {
            uia = (Native.IUIAutomation)new Native.CUIAutomation();
            all = uia.CreateTrueCondition();
            root = uia.ElementFromHandle(tray);
            elements = root.FindAll(Native.UIA_TreeScope_Descendants, all);

            int count = elements.Length;
            for (int i = 0; i < count; i++)
            {
                Native.IUIAutomationElement? el = null;
                try
                {
                    el = elements.GetElement(i);
                    string cls = el.GetCurrentPropertyValue(Native.UIA_ClassNamePropertyId) as string ?? "";
                    if (!string.Equals(cls, TaskbarButtonClass, StringComparison.Ordinal)) continue;

                    if (el.GetCurrentPropertyValue(Native.UIA_ControlTypePropertyId) is int controlType
                        && controlType != UIA_ButtonControlTypeId
                        && controlType != 0)
                    {
                        continue;
                    }

                    if (!TryGetRect(el.GetCurrentPropertyValue(Native.UIA_BoundingRectanglePropertyId), out var rect)) continue;
                    if (rect.Width <= 0 || rect.Height <= 0) continue;

                    // Ignore buttons outside the taskbar (tooltips, overflow flyouts, other monitors).
                    int cx = rect.Left + rect.Width / 2;
                    int cy = rect.Top + rect.Height / 2;
                    if (cx < trayRect.Left || cx >= trayRect.Right || cy < trayRect.Top || cy >= trayRect.Bottom) continue;

                    string rawName = (el.GetCurrentPropertyValue(Native.UIA_NamePropertyId) as string ?? "").Trim();
                    string automationId = (el.GetCurrentPropertyValue(Native.UIA_AutomationIdPropertyId) as string ?? "").Trim();
                    string appId = automationId.StartsWith("Appid:", StringComparison.OrdinalIgnoreCase)
                        ? automationId["Appid:".Length..].Trim()
                        : automationId;

                    buttons.Add(new TaskbarButtonInfo
                    {
                        RawName = rawName,
                        AutomationId = automationId,
                        AppId = appId,
                        Rect = rect,
                    });
                }
                catch (Exception ex) when (ex is COMException or InvalidCastException or InvalidOperationException)
                {
                    // A button can disappear while explorer rebuilds the taskbar. Skip that one.
                }
                finally
                {
                    Release(el);
                }
            }
        }
        catch (Exception ex)
        {
            Log.Error("Taskbar scan failed.", ex);
            return result;
        }
        finally
        {
            Release(elements);
            Release(root);
            Release(all);
            Release(uia);
        }

        // The Windows taskbar may briefly return no app buttons while explorer restarts.
        // Treat that as a failed scan so saved groups are never discarded.
        if (buttons.Count == 0) return result;

        var (shortcuts, startMenuShortcuts) = GetShortcutLists();
        var apps = new List<AppInfo>();
        var buttonRects = new Dictionary<string, Native.RECT>(StringComparer.OrdinalIgnoreCase);
        var seenAppIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var visual = new StringBuilder();
        var structural = new StringBuilder();

        foreach (var button in buttons)
        {
            AppInfo app;
            try
            {
                app = ResolveApp(button, shortcuts, startMenuShortcuts);
            }
            catch (Exception ex)
            {
                Log.Error($"Could not resolve taskbar app '{button.RawName}'.", ex);
                app = new AppInfo
                {
                    Key = string.IsNullOrWhiteSpace(button.AppId) ? "name:" + button.RawName : button.AppId,
                    Name = CleanRawName(button.RawName, button.AppId),
                    AppId = button.AppId,
                    Running = LooksRunning(button.RawName),
                };
            }

            if (string.IsNullOrWhiteSpace(app.Key)) app.Key = "name:" + app.Name;
            if (!seenAppIds.Add(app.Key))
            {
                // Defensive: keep every real taskbar button visible even if explorer reports the same ID twice.
                app.Key = app.Key + "#" + apps.Count.ToString(CultureInfo.InvariantCulture);
                seenAppIds.Add(app.Key);
            }
            if (string.IsNullOrWhiteSpace(app.Name)) app.Name = CleanRawName(button.RawName, button.AppId);

            apps.Add(app);
            buttonRects[app.Key] = button.Rect;
            structural.Append(app.Key).Append('|')
                .Append(button.Rect.Left).Append(',').Append(button.Rect.Top).Append(',')
                .Append(button.Rect.Right).Append(',').Append(button.Rect.Bottom).Append('|')
                .Append(app.Name).Append('\n');
            visual.Append(app.Key).Append('|').Append(app.Running ? '1' : '0').Append('\n');
        }

        return new TaskbarScanResult
        {
            Success = true,
            TaskbarRect = trayRect,
            Buttons = buttons,
            Apps = apps,
            ButtonRects = buttonRects,
            FirstButtonLeft = buttons.Min(b => b.Rect.Left),
            LastButtonRight = buttons.Max(b => b.Rect.Right),
            StructuralSignature = structural.ToString(),
            VisualSignature = visual.ToString(),
        };
    }

    private static readonly object CacheGate = new();
    private static readonly Dictionary<string, AppInfo> ResolveCache = new(StringComparer.OrdinalIgnoreCase);
    private static readonly Dictionary<string, string?> AppsFolderNameCache = new(StringComparer.OrdinalIgnoreCase);
    private static readonly Dictionary<string, string?> ShellDisplayNameCache = new(StringComparer.OrdinalIgnoreCase);
    private static List<PinnedShortcut>? _pinnedShortcutCache;
    private static List<PinnedShortcut>? _startMenuShortcutCache;
    private static DateTime _shortcutCacheAt;

    private static (List<PinnedShortcut> Pinned, List<PinnedShortcut> StartMenu) GetShortcutLists()
    {
        lock (CacheGate)
        {
            if (_pinnedShortcutCache is not null && _startMenuShortcutCache is not null
                && (DateTime.UtcNow - _shortcutCacheAt).TotalSeconds < 60)
            {
                return (_pinnedShortcutCache, _startMenuShortcutCache);
            }
            var pinned = LoadPinnedShortcuts();
            var start = LoadStartMenuShortcuts(pinned);
            _pinnedShortcutCache = pinned;
            _startMenuShortcutCache = start;
            _shortcutCacheAt = DateTime.UtcNow;
            // App names can follow a changed shortcut, so resolve them again.
            ResolveCache.Clear();
            return (pinned, start);
        }
    }

    private static AppInfo ResolveApp(TaskbarButtonInfo button, List<PinnedShortcut> shortcuts, List<PinnedShortcut> startMenuShortcuts)
    {
        string appId = button.AppId.Trim();
        string raw = button.RawName;
        bool running = LooksRunning(raw);
        string key = string.IsNullOrWhiteSpace(appId) ? "name:" + CleanRawName(raw, appId) : appId;
        string cacheKey = key + "|" + CleanRawName(raw, appId);
        lock (CacheGate)
        {
            if (ResolveCache.TryGetValue(cacheKey, out var cached))
            {
                var copy = cached.Clone();
                copy.Running = running;
                return copy;
            }
        }
        var resolved = ResolveAppUncached(button, shortcuts, startMenuShortcuts, appId, raw, running, key);
        lock (CacheGate)
        {
            ResolveCache[cacheKey] = resolved.Clone();
        }
        return resolved;
    }

    private static AppInfo ResolveAppUncached(TaskbarButtonInfo button, List<PinnedShortcut> shortcuts, List<PinnedShortcut> startMenuShortcuts, string appId, string raw, bool running, string key)
    {
        var anyShortcut = MatchShortcut(raw, shortcuts) ?? MatchShortcut(raw, startMenuShortcuts);

        // 1. Packaged app (AUMID contains '!'). The shell knows its localized display name and icon.
        if (appId.Contains('!'))
        {
            string? shellName = GetAppsFolderDisplayName(appId);
            return new AppInfo
            {
                Key = key,
                AppId = appId,
                Name = !string.IsNullOrWhiteSpace(shellName) ? shellName! : CleanRawName(raw, appId),
                Aumid = appId,
                IconSource = "aumid:" + appId,
                Running = running,
            };
        }

        // 2. Classic app whose AppID is an executable path (directly, or through a known-folder GUID).
        string? exePath = ExpandAppIdToExePath(appId);
        if (exePath is not null)
        {
            string name = anyShortcut?.Name ?? CleanRawName(raw, appId);
            if (string.IsNullOrWhiteSpace(name)) name = GetExeDisplayName(exePath) ?? "App";
            return new AppInfo
            {
                Key = key,
                AppId = appId,
                Name = name,
                ExePath = exePath,
                ShortcutPath = anyShortcut?.FilePath,
                IconSource = "path:" + exePath,
                Running = running,
            };
        }

        // 3. Pinned shortcut in the user's taskbar folder. Match by name so every UI language works.
        var shortcut = MatchShortcut(raw, shortcuts);
        if (shortcut is not null)
        {
            return new AppInfo
            {
                Key = key,
                AppId = appId,
                Name = shortcut.Name,
                ShortcutPath = shortcut.FilePath,
                IconSource = "path:" + shortcut.FilePath,
                Running = running,
            };
        }

        // 4. Well-known shell apps that do not expose their executable in the AppID.
        if (string.Equals(appId, "Microsoft.Windows.Explorer", StringComparison.OrdinalIgnoreCase))
        {
            string explorer = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "explorer.exe");
            return new AppInfo
            {
                Key = key,
                AppId = appId,
                Name = CleanRawName(raw, appId) is { Length: > 0 } clean && !string.Equals(clean, appId, StringComparison.OrdinalIgnoreCase)
                    ? clean
                    : GetExeDisplayName(explorer) ?? "File Explorer",
                ExePath = explorer,
                IconSource = "path:" + explorer,
                Running = running,
            };
        }

        // 5. Apps pinned through the registry instead of the taskbar shortcut folder (for example Steam).
        if (anyShortcut is not null)
        {
            return new AppInfo
            {
                Key = key,
                AppId = appId,
                Name = anyShortcut.Name,
                ShortcutPath = anyShortcut.FilePath,
                IconSource = "path:" + anyShortcut.FilePath,
                Running = running,
            };
        }

        // 6. Unknown shell item: still show it and keep its place. It may not be launchable.
        return new AppInfo
        {
            Key = key,
            AppId = appId,
            Name = CleanRawName(raw, appId),
            Running = running,
        };
    }

    private static string? ExpandAppIdToExePath(string appId)
    {
        if (string.IsNullOrWhiteSpace(appId)) return null;
        string value = appId.Trim().Trim('"');
        if (value.StartsWith('{'))
        {
            int end = value.IndexOf('}');
            if (end > 0)
            {
                string guid = value[..(end + 1)];
                if (!KnownFolderIds.TryGetValue(guid, out var folder)) return null;
                string rest = value[(end + 1)..].TrimStart('\\', '/');
                string root = Environment.GetFolderPath(folder);
                if (string.IsNullOrEmpty(root)) return null;
                value = Path.Combine(root, rest.Replace('/', '\\'));
            }
        }

        if (!Path.IsPathFullyQualified(value)) return null;
        if (!value.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)) return null;
        return File.Exists(value) ? value : null;
    }

    private static List<PinnedShortcut> LoadPinnedShortcuts()
    {
        var list = new List<PinnedShortcut>();
        try
        {
            string folder = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                "Microsoft", "Internet Explorer", "Quick Launch", "User Pinned", "TaskBar");
            if (!Directory.Exists(folder)) return list;
            foreach (string file in Directory.EnumerateFiles(folder, "*.lnk"))
            {
                string name = Path.GetFileNameWithoutExtension(file);
                string norm = NormalizeForCompare(name);
                if (norm.Length > 0) list.Add(new PinnedShortcut(name, file, norm));
            }
            list.Sort((a, b) => b.Norm.Length.CompareTo(a.Norm.Length));
        }
        catch (Exception ex)
        {
            Log.Error("Could not read pinned taskbar shortcuts.", ex);
        }
        return list;
    }

    private static List<PinnedShortcut> LoadStartMenuShortcuts(List<PinnedShortcut> alreadyKnown)
    {
        var list = new List<PinnedShortcut>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        try
        {
            string[] roots =
            {
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonStartMenu), "Programs"),
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.StartMenu), "Programs"),
            };
            foreach (string root in roots)
            {
                if (!Directory.Exists(root)) continue;
                foreach (string file in Directory.EnumerateFiles(root, "*.lnk", SearchOption.AllDirectories).Take(600))
                {
                    if (!seen.Add(file)) continue;
                    string name = Path.GetFileNameWithoutExtension(file);
                    string norm = NormalizeForCompare(name);
                    if (norm.Length == 0) continue;
                    if (alreadyKnown.Any(p => p.Norm == norm && string.Equals(p.Name, name, StringComparison.OrdinalIgnoreCase))) continue;
                    list.Add(new PinnedShortcut(name, file, norm));
                }
            }
            list.Sort((a, b) => b.Norm.Length.CompareTo(a.Norm.Length));
        }
        catch (Exception ex)
        {
            Log.Error("Could not read Start menu shortcuts.", ex);
        }
        return list;
    }

    private static PinnedShortcut? MatchShortcut(string rawName, List<PinnedShortcut> shortcuts)
    {
        string rawNorm = NormalizeForCompare(rawName);
        if (rawNorm.Length == 0) return null;
        foreach (var sc in shortcuts)
        {
            if (rawNorm.StartsWith(sc.Norm, StringComparison.Ordinal)) return sc;
        }
        return null;
    }

    public static bool LooksRunning(string rawName)
    {
        if (string.IsNullOrWhiteSpace(rawName)) return false;
        string lower = rawName.ToLowerInvariant();
        foreach (string marker in RunningMarkers)
        {
            if (lower.Contains(marker, StringComparison.Ordinal)) return true;
        }
        // "Name - 2 ..." is how the taskbar labels running apps with open windows in every language.
        return Regex.IsMatch(lower, @"\s-\s\d+\s");
    }

    private static string CleanRawName(string rawName, string appId)
    {
        string name = rawName.Trim().Trim('\u00A0', ' ');
        name = Regex.Replace(name, @"\s+-\s+\d+\s+.*$", "");
        foreach (string token in PinnedSuffixTokens)
        {
            if (name.EndsWith(" " + token, StringComparison.OrdinalIgnoreCase))
            {
                name = name[..^(token.Length + 1)].TrimEnd();
                break;
            }
        }
        if (string.IsNullOrWhiteSpace(name)) name = string.IsNullOrWhiteSpace(appId) ? "App" : appId;
        return name;
    }

    private static string? GetAppsFolderDisplayName(string aumid)
    {
        lock (CacheGate)
        {
            if (AppsFolderNameCache.TryGetValue(aumid, out var cached)) return cached;
        }
        string? result = GetAppsFolderDisplayNameUncached(aumid);
        lock (CacheGate)
        {
            AppsFolderNameCache[aumid] = result;
        }
        return result;
    }

    private static string? GetAppsFolderDisplayNameUncached(string aumid)
    {
        IntPtr pidl = IntPtr.Zero;
        try
        {
            if (Native.SHParseDisplayName("shell:AppsFolder\\" + aumid, IntPtr.Zero, out pidl, 0, out _) != 0 || pidl == IntPtr.Zero)
            {
                return null;
            }
            var info = new Native.SHFILEINFO();
            uint size = (uint)Marshal.SizeOf<Native.SHFILEINFO>();
            Native.SHGetFileInfo(pidl, 0, ref info, size, Native.SHGFI_PIDL | Native.SHGFI_DISPLAYNAME);
            string name = (info.szDisplayName ?? "").Trim();
            if (name.Length == 0 || name.StartsWith("shell:", StringComparison.OrdinalIgnoreCase) || name.Contains('\\'))
            {
                return null;
            }
            return name;
        }
        catch
        {
            return null;
        }
        finally
        {
            if (pidl != IntPtr.Zero) Native.ILFree(pidl);
        }
    }

    public static string? GetExeDisplayName(string exePath)
    {
        string? fromShell = GetShellDisplayName(exePath);
        if (!string.IsNullOrWhiteSpace(fromShell)) return fromShell;
        try
        {
            var info = FileVersionInfo.GetVersionInfo(exePath);
            if (!string.IsNullOrWhiteSpace(info.FileDescription)) return info.FileDescription.Trim();
        }
        catch
        {
            // Fall back to the caller's name cleanup.
        }
        return null;
    }

    public static string? GetShellDisplayName(string path)
    {
        lock (CacheGate)
        {
            if (ShellDisplayNameCache.TryGetValue(path, out var cached)) return cached;
        }
        string? result = GetShellDisplayNameUncached(path);
        lock (CacheGate)
        {
            ShellDisplayNameCache[path] = result;
        }
        return result;
    }

    private static string? GetShellDisplayNameUncached(string path)
    {
        try
        {
            var info = new Native.SHFILEINFO();
            uint size = (uint)Marshal.SizeOf<Native.SHFILEINFO>();
            IntPtr res = Native.SHGetFileInfo(path, 0, ref info, size, Native.SHGFI_DISPLAYNAME);
            if (res == IntPtr.Zero) return null;
            string name = (info.szDisplayName ?? "").Trim();
            return name.Length == 0 ? null : name;
        }
        catch
        {
            return null;
        }
    }

    private static bool TryGetRect(object? value, out Native.RECT rect)
    {
        rect = default;
        if (value is double[] d && d.Length == 4)
        {
            rect = new Native.RECT
            {
                Left = (int)Math.Round(d[0]),
                Top = (int)Math.Round(d[1]),
                Right = (int)Math.Round(d[0] + d[2]),
                Bottom = (int)Math.Round(d[1] + d[3]),
            };
            return true;
        }
        if (value is float[] f && f.Length == 4)
        {
            rect = new Native.RECT
            {
                Left = (int)Math.Round(f[0]),
                Top = (int)Math.Round(f[1]),
                Right = (int)Math.Round(f[0] + f[2]),
                Bottom = (int)Math.Round(f[1] + f[3]),
            };
            return true;
        }
        if (value is Array arr && arr.Length == 4)
        {
            try
            {
                double x = Convert.ToDouble(arr.GetValue(0), CultureInfo.InvariantCulture);
                double y = Convert.ToDouble(arr.GetValue(1), CultureInfo.InvariantCulture);
                double w = Convert.ToDouble(arr.GetValue(2), CultureInfo.InvariantCulture);
                double h = Convert.ToDouble(arr.GetValue(3), CultureInfo.InvariantCulture);
                rect = new Native.RECT
                {
                    Left = (int)Math.Round(x),
                    Top = (int)Math.Round(y),
                    Right = (int)Math.Round(x + w),
                    Bottom = (int)Math.Round(y + h),
                };
                return true;
            }
            catch
            {
                return false;
            }
        }
        return false;
    }

    private static void Release(object? comObject)
    {
        if (comObject is null) return;
        try
        {
            if (Marshal.IsComObject(comObject)) Marshal.ReleaseComObject(comObject);
        }
        catch
        {
            // Ignore COM teardown races.
        }
    }
}
