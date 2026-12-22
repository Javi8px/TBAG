namespace TBAG;

public static class Log
{
    private static readonly object Gate = new();
    private static string? _path;

    public static void Initialize(string path)
    {
        _path = path;
    }

    public static void Info(string message) => Write("INFO", message);

    public static void Error(string message, Exception? ex = null)
        => Write("ERROR", ex is null ? message : message + " " + ex);

    private static void Write(string level, string message)
    {
        if (_path is null) return;
        try
        {
            lock (Gate)
            {
                // Keep the log small: rotate at about 256 KB.
                var info = new FileInfo(_path);
                if (info.Exists && info.Length > 256 * 1024)
                {
                    string old = _path + ".old";
                    File.Move(_path, old, overwrite: true);
                }
                File.AppendAllText(_path, $"{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff} [{level}] {message}{Environment.NewLine}");
            }
        }
        catch
        {
            // Logging must never take the UI down.
        }
    }
}
