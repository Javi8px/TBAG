using System.Text.Json.Serialization;

namespace TBAG;

public enum NodeKind
{
    App,
    Group,
}

/// <summary>One launchable application, either mirrored from the real taskbar or stored in a group.</summary>
public sealed class AppInfo
{
    public string Key { get; set; } = "";
    public string Name { get; set; } = "";
    public string AppId { get; set; } = "";
    public string? ExePath { get; set; }
    public string? ShortcutPath { get; set; }
    public string? Aumid { get; set; }
    public string? IconSource { get; set; }
    /// <summary>True for shortcuts, programs, or files added by the user with the + button.</summary>
    public bool IsFile { get; set; }

    [JsonIgnore]
    public bool Running { get; set; }

    public AppInfo Clone() => (AppInfo)MemberwiseClone();

    public void CopyFrom(AppInfo other)
    {
        Name = other.Name;
        AppId = other.AppId;
        ExePath = other.ExePath;
        ShortcutPath = other.ShortcutPath;
        Aumid = other.Aumid;
        IconSource = other.IconSource;
        IsFile = other.IsFile;
        Running = other.Running;
    }
}

/// <summary>A node in the TBAG tree: either an app or a group of nodes.</summary>
public sealed class TbagNode
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public NodeKind Kind { get; set; }
    public string Name { get; set; } = "";
    public AppInfo? App { get; set; }
    public List<TbagNode> Children { get; set; } = new();

    [JsonIgnore]
    public TbagNode? Parent { get; set; }

    [JsonIgnore]
    public bool IsRoot => Parent is null;

    public static TbagNode NewRoot() => new()
    {
        Id = "root",
        Kind = NodeKind.Group,
        Name = "TBAG",
    };

    public static TbagNode NewApp(AppInfo app) => new()
    {
        Id = "app-" + Guid.NewGuid().ToString("N"),
        Kind = NodeKind.App,
        Name = app.Name,
        App = app,
    };

    public static TbagNode NewGroup(string name) => new()
    {
        Id = "group-" + Guid.NewGuid().ToString("N"),
        Kind = NodeKind.Group,
        Name = name,
    };
}

public sealed class TbagState
{
    public TbagNode Root { get; set; } = TbagNode.NewRoot();
    public int NextGroupNumber { get; set; } = 1;
}

public static class NodeExtensions
{
    /// <summary>Returns the node and all descendants, in display order.</summary>
    public static IEnumerable<TbagNode> SelfAndDescendants(this TbagNode node)
    {
        yield return node;
        foreach (var child in node.Children)
        {
            foreach (var d in child.SelfAndDescendants())
            {
                yield return d;
            }
        }
    }

    public static IEnumerable<TbagNode> Descendants(this TbagNode node)
        => node.SelfAndDescendants().Skip(1);

    public static void FixParentLinks(this TbagNode node, TbagNode? parent = null)
    {
        node.Parent = parent;
        foreach (var child in node.Children)
        {
            child.FixParentLinks(node);
        }
    }

    public static TbagNode? FindNode(this TbagNode root, string id)
    {
        foreach (var n in root.SelfAndDescendants())
        {
            if (n.Id == id) return n;
        }
        return null;
    }

    public static bool IsRunning(this TbagNode node)
    {
        if (node.Kind == NodeKind.App) return node.App?.Running == true;
        return node.Children.Any(IsRunning);
    }

    /// <summary>First apps in this node, in display order, up to max. Subgroups are flattened.</summary>
    public static IEnumerable<AppInfo> FirstApps(this TbagNode node, int max)
    {
        int count = 0;
        foreach (var d in node.Descendants())
        {
            if (d.Kind == NodeKind.App && d.App is not null)
            {
                yield return d.App;
                if (++count >= max) yield break;
            }
        }
    }

    public static int AppCount(this TbagNode node)
        => node.Descendants().Count(n => n.Kind == NodeKind.App);

    public static bool ContainsNode(this TbagNode ancestor, TbagNode candidate)
        => ancestor.SelfAndDescendants().Any(n => ReferenceEquals(n, candidate));

    public static string DisplaySummary(this TbagNode node)
    {
        if (node.Kind == NodeKind.App) return node.App?.Name ?? node.Name;
        var names = node.FirstApps(6).Select(a => a.Name).ToList();
        int total = node.AppCount();
        if (names.Count == 0) return node.Name;
        string text = string.Join(", ", names);
        if (total > names.Count) text += ", …";
        return text;
    }
}
