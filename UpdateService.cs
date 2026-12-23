using System.Diagnostics;
using System.Net.Http;
using System.Reflection;
using System.Text.Json;

namespace TBAG;

/// <summary>Result of an update check.</summary>
internal sealed record UpdateInfo(bool Available, string LatestVersion, string DownloadUrl, string Message);

/// <summary>Checks for a newer TBAG version on GitHub Releases and installs it.</summary>
internal static class UpdateService
{
    private const string LatestReleaseApiUrl = "https://api.github.com/repos/Javi8px/TBAG-updates/releases/latest";
    private const string InstallerAssetName = "TBAG-Setup.exe";

    public static string CurrentVersion
        => Assembly.GetExecutingAssembly().GetName().Version?.ToString(3) ?? "1.0.0";

    private static HttpClient CreateHttp()
    {
        var http = new HttpClient { Timeout = TimeSpan.FromSeconds(30) };
        http.DefaultRequestHeaders.UserAgent.ParseAdd("TBAG/" + CurrentVersion);
        http.DefaultRequestHeaders.Accept.ParseAdd("application/vnd.github+json");
        return http;
    }

    public static async Task<UpdateInfo> CheckForUpdatesAsync()
    {
        try
        {
            using var http = CreateHttp();
            string json = await http.GetStringAsync(LatestReleaseApiUrl);
            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;
            string latest = root.TryGetProperty("tag_name", out var t) ? (t.GetString() ?? "").TrimStart('v', 'V') : "";
            string url = "";
            if (root.TryGetProperty("assets", out var assets) && assets.ValueKind == JsonValueKind.Array)
            {
                foreach (var asset in assets.EnumerateArray())
                {
                    string name = asset.TryGetProperty("name", out var n) ? n.GetString() ?? "" : "";
                    bool isInstaller = string.Equals(name, InstallerAssetName, StringComparison.OrdinalIgnoreCase)
                        || (name.StartsWith("TBAG-Setup", StringComparison.OrdinalIgnoreCase)
                            && name.EndsWith(".exe", StringComparison.OrdinalIgnoreCase));
                    if (!isInstaller) continue;
                    url = asset.TryGetProperty("browser_download_url", out var u) ? u.GetString() ?? "" : "";
                    if (string.Equals(name, InstallerAssetName, StringComparison.OrdinalIgnoreCase)) break;
                }
            }
            if (string.IsNullOrWhiteSpace(latest))
            {
                return new UpdateInfo(false, "", "", Strings.T("update_no_version"));
            }
            if (!Version.TryParse(latest, out var latestVersion) || !Version.TryParse(CurrentVersion, out var currentVersion))
            {
                return new UpdateInfo(false, "", "", Strings.F("update_cannot_compare", latest, CurrentVersion));
            }
            if (latestVersion > currentVersion)
            {
                if (string.IsNullOrWhiteSpace(url))
                {
                    return new UpdateInfo(false, "", "", Strings.F("update_available", latest, CurrentVersion));
                }
                return new UpdateInfo(true, latest, url, Strings.F("update_available", latest, CurrentVersion));
            }
            return new UpdateInfo(false, "", "", Strings.F("update_up_to_date", CurrentVersion));
        }
        catch (Exception ex)
        {
            Log.Error("Update check failed.", ex);
            return new UpdateInfo(false, "", "", Strings.T("update_failed"));
        }
    }

    /// <summary>Downloads the installer to the temp folder and returns its path.</summary>
    public static async Task<string> DownloadInstallerAsync(string url, string version, IProgress<int>? progress, CancellationToken ct = default)
    {
        string path = Path.Combine(Path.GetTempPath(), $"TBAG-Setup-{version}.exe");
        using var http = CreateHttp();
        using var response = await http.GetAsync(url, HttpCompletionOption.ResponseHeadersRead, ct);
        response.EnsureSuccessStatusCode();
        long total = response.Content.Headers.ContentLength ?? -1;
        await using var input = await response.Content.ReadAsStreamAsync(ct);
        await using var output = File.Create(path);
        byte[] buffer = new byte[81920];
        long readTotal = 0;
        int lastPercent = -1;
        int read;
        while ((read = await input.ReadAsync(buffer, ct)) > 0)
        {
            await output.WriteAsync(buffer.AsMemory(0, read), ct);
            readTotal += read;
            int percent = total > 0 ? (int)(readTotal * 100 / total) : 0;
            if (percent != lastPercent)
            {
                lastPercent = percent;
                progress?.Report(percent);
            }
        }
        return path;
    }

    /// <summary>Starts the installer silently and asks it to start TBAG again when it is done.</summary>
    public static void StartInstaller(string installerPath)
    {
        var psi = new ProcessStartInfo
        {
            FileName = installerPath,
            Arguments = "/VERYSILENT /SUPPRESSMSGBOXES /NORESTART /TASKS=startup /AUTOSTART=1",
            UseShellExecute = true,
            Verb = "runas",
        };
        Process.Start(psi);
    }
}
