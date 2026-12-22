using System.Text.Json;

namespace TBAG;

/// <summary>Loads and saves the group tree in %LOCALAPPDATA%\TBAG\groups.json.</summary>
public sealed class TbagStore
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true,
    };

    public string DataDirectory { get; }
    public string StatePath { get; }
    public string IconCacheDirectory { get; }
    public string LogPath { get; }
    public string SettingsPath { get; }

    public TbagStore()
    {
        DataDirectory = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "TBAG");
        StatePath = Path.Combine(DataDirectory, "groups.json");
        IconCacheDirectory = Path.Combine(DataDirectory, "icons");
        LogPath = Path.Combine(DataDirectory, "tbag.log");
        SettingsPath = Path.Combine(DataDirectory, "settings.json");
        Directory.CreateDirectory(DataDirectory);
        Directory.CreateDirectory(IconCacheDirectory);
    }

    public TbagState Load()
    {
        try
        {
            if (File.Exists(StatePath))
            {
                string json = File.ReadAllText(StatePath);
                var state = JsonSerializer.Deserialize<TbagState>(json, JsonOptions);
                if (state?.Root is not null)
                {
                    Normalize(state);
                    return state;
                }
            }
        }
        catch (Exception ex)
        {
            Log.Error("Could not load groups.json; starting with a clean layout.", ex);
            try
            {
                File.Copy(StatePath, StatePath + ".broken", overwrite: true);
            }
            catch
            {
                // A broken state file must never stop the app.
            }
        }

        var fresh = new TbagState();
        Normalize(fresh);
        return fresh;
    }

    public void Save(TbagState state)
    {
        try
        {
            string temp = StatePath + ".tmp";
            string json = JsonSerializer.Serialize(state, JsonOptions);
            File.WriteAllText(temp, json);
            File.Move(temp, StatePath, overwrite: true);
        }
        catch (Exception ex)
        {
            Log.Error("Could not save groups.json.", ex);
        }
    }

    public TbagSettings LoadSettings()
    {
        try
        {
            if (File.Exists(SettingsPath))
            {
                var settings = JsonSerializer.Deserialize<TbagSettings>(File.ReadAllText(SettingsPath), JsonOptions);
                if (settings is not null)
                {
                    if (!Enum.IsDefined(typeof(PanelThemeMode), settings.PanelTheme))
                    {
                        settings.PanelTheme = PanelThemeMode.Taskbar;
                    }
                    if (string.IsNullOrWhiteSpace(settings.CustomPanelColor))
                    {
                        settings.CustomPanelColor = "#F2242424";
                    }
                    return settings;
                }
            }
        }
        catch (Exception ex)
        {
            Log.Error("Could not load settings.json; using defaults.", ex);
        }
        return new TbagSettings();
    }

    public void SaveSettings(TbagSettings settings)
    {
        try
        {
            string temp = SettingsPath + ".tmp";
            File.WriteAllText(temp, JsonSerializer.Serialize(settings, JsonOptions));
            File.Move(temp, SettingsPath, overwrite: true);
        }
        catch (Exception ex)
        {
            Log.Error("Could not save settings.json.", ex);
        }
    }

    private static void Normalize(TbagState state)
    {
        state.Root ??= TbagNode.NewRoot();
        state.Root.Kind = NodeKind.Group;
        state.Root.Name = "TBAG";
        state.Root.Parent = null;
        state.NextGroupNumber = Math.Max(1, state.NextGroupNumber);

        // Drop malformed nodes and make sure every group has a usable ID and every app has data.
        Clean(state.Root, isRoot: true);
        state.Root.FixParentLinks();
    }

    private static void Clean(TbagNode node, bool isRoot)
    {
        if (string.IsNullOrWhiteSpace(node.Id)) node.Id = Guid.NewGuid().ToString("N");
        if (!isRoot) node.Parent = null;

        if (node.Kind == NodeKind.App)
        {
            node.Children.Clear();
            if (node.App is null)
            {
                node.App = new AppInfo { Key = node.Id, Name = node.Name };
            }
            if (string.IsNullOrWhiteSpace(node.App.Key)) node.App.Key = node.Id;
            if (string.IsNullOrWhiteSpace(node.Name)) node.Name = node.App.Name;
            return;
        }

        node.App = null;
        node.Children.RemoveAll(c => c is null);
        foreach (var child in node.Children)
        {
            Clean(child, isRoot: false);
        }
        if (string.IsNullOrWhiteSpace(node.Name)) node.Name = "Group";
    }

    /// <summary>
    /// Merges a fresh taskbar scan into the saved tree. Grouped apps stay grouped.
    /// Ungrouped apps follow the real taskbar. New taskbar apps are appended at the end.
    /// </summary>
    public static bool Reconcile(TbagState state, IReadOnlyList<AppInfo> liveApps)
    {
        var root = state.Root;
        var live = new Dictionary<string, AppInfo>(StringComparer.OrdinalIgnoreCase);
        foreach (var app in liveApps)
        {
            if (!string.IsNullOrEmpty(app.Key)) live[app.Key] = app;
        }
        if (live.Count == 0) return false;

        bool changed = false;

        // Ungrouped root apps that are no longer on the real taskbar leave the TBAG strip.
        // File items added with + stay until the user removes them.
        int removed = root.Children.RemoveAll(n =>
            n.Kind == NodeKind.App && (n.App is null || (!live.ContainsKey(n.App.Key) && !n.App.IsFile)));
        changed |= removed > 0;

        // Apps already inside a group also live on the real taskbar. Remember which keys are
        // present in the tree before metadata is refreshed.
        var present = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var n in root.Descendants())
        {
            if (n.Kind == NodeKind.App && n.App is not null && present.Add(n.App.Key))
            {
                // Duplicate references to the same app are not useful. Keep the first one.
            }
        }

        // Refresh metadata and running state for every known app. Apps in groups but not on the
        // taskbar stay launchable from their saved data, with no running dot.
        foreach (var n in root.Descendants())
        {
            if (n.Kind != NodeKind.App || n.App is null) continue;
            if (live.TryGetValue(n.App.Key, out var fresh))
            {
                n.App.CopyFrom(fresh);
                n.Name = fresh.Name;
            }
            else
            {
                n.App.Running = false;
            }
        }

        // New taskbar apps are not in any group yet. Append them at the end of the strip.
        foreach (var app in liveApps)
        {
            if (present.Contains(app.Key)) continue;
            var node = TbagNode.NewApp(app.Clone());
            root.Children.Add(node);
            present.Add(app.Key);
            changed = true;
        }

        changed |= PruneEmptyGroups(root);
        root.FixParentLinks();
        return changed;
    }

    private static bool PruneEmptyGroups(TbagNode node)
    {
        bool changed = false;
        for (int i = node.Children.Count - 1; i >= 0; i--)
        {
            var child = node.Children[i];
            if (child.Kind != NodeKind.Group) continue;
            changed |= PruneEmptyGroups(child);
            if (child.Children.Count == 0)
            {
                node.Children.RemoveAt(i);
                changed = true;
            }
        }
        return changed;
    }
}
