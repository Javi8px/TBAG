using System.Net.Http;
using System.Reflection;
using System.Text.Json;

namespace TBAG;

/// <summary>Checks for a newer TBAG version from an update manifest.</summary>
internal static class UpdateService
{
    // URL of a JSON manifest: {"version":"1.0.1","url":"https://..."}.
    // Leave empty to disable online update checks.
    private const string ManifestUrl = "";

    public static string CurrentVersion
        => Assembly.GetExecutingAssembly().GetName().Version?.ToString(3) ?? "1.0.0";

    public static bool IsConfigured => !string.IsNullOrWhiteSpace(ManifestUrl);

    public static async Task<string> CheckForUpdatesAsync()
    {
        if (!IsConfigured) return Strings.T("update_not_set_up");

        try
        {
            using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(10) };
            http.DefaultRequestHeaders.UserAgent.ParseAdd("TBAG/" + CurrentVersion);
            string json = await http.GetStringAsync(ManifestUrl);
            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;
            string latest = root.TryGetProperty("version", out var v) ? v.GetString() ?? "" : "";
            string url = root.TryGetProperty("url", out var u) ? u.GetString() ?? "" : "";
            if (string.IsNullOrWhiteSpace(latest)) return Strings.T("update_no_version");
            if (!Version.TryParse(latest, out var latestVersion) || !Version.TryParse(CurrentVersion, out var currentVersion))
            {
                return Strings.F("update_cannot_compare", latest, CurrentVersion);
            }
            if (latestVersion > currentVersion)
            {
                return string.IsNullOrWhiteSpace(url)
                    ? Strings.F("update_available", latest, CurrentVersion)
                    : Strings.F("update_available_url", latest, CurrentVersion, url);
            }
            return Strings.F("update_up_to_date", CurrentVersion);
        }
        catch (Exception ex)
        {
            Log.Error("Update check failed.", ex);
            return Strings.T("update_failed");
        }
    }
}
