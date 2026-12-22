using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using Microsoft.UI.Xaml.Media.Imaging;
using Windows.Storage.Streams;

namespace TBAG;

/// <summary>Extracts high-resolution shell icons once, caches them as PNG, and loads BitmapImages.</summary>
public sealed class IconService
{
    private readonly string _cacheDir;
    private readonly Dictionary<string, Task<BitmapImage?>> _cache = new(StringComparer.OrdinalIgnoreCase);
    private readonly SemaphoreSlim _extractGate = new(2, 2);

    public IconService(string cacheDir)
    {
        _cacheDir = cacheDir;
        Directory.CreateDirectory(_cacheDir);
    }

    /// <summary>
    /// Loads the app icon as a bitmap decoded straight to <paramref name="pixelSize"/> physical
    /// pixels. Decoding at the exact on-screen pixel size lets WIC do the high-quality downscale
    /// once, so XAML draws the bitmap 1:1 instead of resampling a 256px PNG on every frame
    /// (which makes the small taskbar icons look soft).
    /// </summary>
    public Task<BitmapImage?> GetImageAsync(AppInfo app, int pixelSize = 0)
    {
        string? source = app.IconSource;
        if (string.IsNullOrWhiteSpace(source)) return Task.FromResult<BitmapImage?>(null);

        string cacheKey = CacheKey(source);
        int target = pixelSize > 0 ? Math.Clamp(pixelSize, 8, 1024) : 0;
        string memoryKey = target > 0 ? $"{cacheKey}@{target}" : cacheKey;
        lock (_cache)
        {
            if (_cache.TryGetValue(memoryKey, out var existing)) return existing;
            var task = LoadOrExtractAsync(source, cacheKey, target);
            _cache[memoryKey] = task;
            return task;
        }
    }

    private async Task<BitmapImage?> LoadOrExtractAsync(string source, string cacheKey, int pixelSize)
    {
        string path = Path.Combine(_cacheDir, cacheKey + ".png");
        try
        {
            if (!File.Exists(path))
            {
                await _extractGate.WaitAsync();
                try
                {
                    if (!File.Exists(path))
                    {
                        string? created = await Task.Run(() => ExtractToPng(source, path));
                        if (created is null) return null;
                    }
                }
                finally
                {
                    _extractGate.Release();
                }
            }

            return await LoadBitmapAsync(path, pixelSize);
        }
        catch (Exception ex)
        {
            Log.Error($"Could not load icon for {source}.", ex);
            return null;
        }
    }

    private static async Task<BitmapImage?> LoadBitmapAsync(string path, int pixelSize)
    {
        try
        {
            using IRandomAccessStream stream = await FileRandomAccessStream.OpenAsync(path, Windows.Storage.FileAccessMode.Read);
            var bitmap = new BitmapImage();
            if (pixelSize > 0)
            {
                bitmap.DecodePixelWidth = pixelSize;
                bitmap.DecodePixelHeight = pixelSize;
            }
            await bitmap.SetSourceAsync(stream);
            return bitmap;
        }
        catch
        {
            return null;
        }
    }

    private static string CacheKey(string source)
    {
        // The version prefix invalidates old cache files when extraction rules change.
        byte[] hash = SHA1.HashData(Encoding.UTF8.GetBytes("v4:" + source));
        return Convert.ToHexString(hash, 0, 8).ToLowerInvariant();
    }

    /// <summary>
    /// The 256px shell image list sometimes contains a 48px image drawn in the top-left corner for
    /// shortcuts. Reject that result so the caller can use the proper 48px image instead.
    /// </summary>
    private static bool IsUsableIcon(IntPtr hIcon)
    {
        if (hIcon == IntPtr.Zero) return false;
        try
        {
            using Icon icon = (Icon)Icon.FromHandle(hIcon).Clone();
            using Bitmap bitmap = icon.ToBitmap();
            if (bitmap.Width < 128) return true; // 32px or 48px icons are valid fallbacks

            BitmapData data = bitmap.LockBits(new Rectangle(0, 0, bitmap.Width, bitmap.Height), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
            try
            {
                int minX = bitmap.Width, minY = bitmap.Height, maxX = -1, maxY = -1;
                unsafe
                {
                    byte* scan0 = (byte*)data.Scan0;
                    for (int y = 0; y < bitmap.Height; y++)
                    {
                        byte* row = scan0 + y * data.Stride;
                        for (int x = 0; x < bitmap.Width; x++)
                        {
                            if (row[x * 4 + 3] > 16)
                            {
                                if (x < minX) minX = x;
                                if (x > maxX) maxX = x;
                                if (y < minY) minY = y;
                                if (y > maxY) maxY = y;
                            }
                        }
                    }
                }
                if (maxX < 0 || maxY < 0) return false;
                int contentWidth = maxX - minX + 1;
                int contentHeight = maxY - minY + 1;
                int largeSide = Math.Max(bitmap.Width, bitmap.Height);
                // A 48px icon dropped in the corner of a 256px canvas covers under 25%; a real
                // large icon with generous transparent padding still covers more than a third.
                return Math.Max(contentWidth, contentHeight) >= largeSide * 0.35;
            }
            finally
            {
                bitmap.UnlockBits(data);
            }
        }
        catch
        {
            return false;
        }
    }

    private static IntPtr GetBestIcon(int imageIndex)
    {
        if (imageIndex < 0) return IntPtr.Zero;
        foreach (int size in new[] { Native.SHIL_JUMBO, Native.SHIL_EXTRALARGE, Native.SHIL_LARGE })
        {
            IntPtr hIcon = Native.GetIconFromImageListIndex(imageIndex, size);
            if (hIcon == IntPtr.Zero) continue;
            if (IsUsableIcon(hIcon)) return hIcon;
            Native.DestroyIcon(hIcon);
        }
        return IntPtr.Zero;
    }

    /// <summary>Extracts an icon to a PNG file. Runs on a worker thread. Returns the PNG path or null.</summary>
    private static string? ExtractToPng(string source, string destination)
    {
        IntPtr hIcon = IntPtr.Zero;
        bool ownsIcon = false;

        try
        {
            if (source.StartsWith("aumid:", StringComparison.OrdinalIgnoreCase))
            {
                string aumid = source["aumid:".Length..];
                IntPtr pidl = IntPtr.Zero;
                try
                {
                    if (Native.SHParseDisplayName("shell:AppsFolder\\" + aumid, IntPtr.Zero, out pidl, 0, out _) != 0 || pidl == IntPtr.Zero)
                    {
                        return null;
                    }

                    var info = new Native.SHFILEINFO();
                    uint size = (uint)Marshal.SizeOf<Native.SHFILEINFO>();
                    if (Native.SHGetFileInfo(pidl, 0, ref info, size, Native.SHGFI_PIDL | Native.SHGFI_SYSICONINDEX | Native.SHGFI_LARGEICON) != IntPtr.Zero
                        && info.iIcon >= 0)
                    {
                        hIcon = GetBestIcon(info.iIcon);
                        ownsIcon = hIcon != IntPtr.Zero;
                    }

                    if (hIcon == IntPtr.Zero)
                    {
                        info = new Native.SHFILEINFO();
                        if (Native.SHGetFileInfo(pidl, 0, ref info, size, Native.SHGFI_PIDL | Native.SHGFI_ICON | Native.SHGFI_LARGEICON) != IntPtr.Zero
                            && info.hIcon != IntPtr.Zero)
                        {
                            hIcon = info.hIcon;
                            ownsIcon = true;
                        }
                    }
                }
                finally
                {
                    if (pidl != IntPtr.Zero) Native.ILFree(pidl);
                }
            }
            else
            {
                string path = source.StartsWith("path:", StringComparison.OrdinalIgnoreCase)
                    ? source["path:".Length..]
                    : source;
                if (!File.Exists(path)) return null;

                uint size = (uint)Marshal.SizeOf<Native.SHFILEINFO>();

                // A .lnk icon usually includes the shortcut-arrow badge, which the real taskbar does
                // not show. Resolve the shortcut's icon file and index and extract that icon directly.
                if (path.EndsWith(".lnk", StringComparison.OrdinalIgnoreCase))
                {
                    var location = new Native.SHFILEINFO();
                    if (Native.SHGetFileInfo(path, 0, ref location, size, Native.SHGFI_ICONLOCATION) != IntPtr.Zero
                        && !string.IsNullOrWhiteSpace(location.szDisplayName))
                    {
                        string iconFile = Environment.ExpandEnvironmentVariables(location.szDisplayName);
                        IntPtr candidate = Native.ExtractIconAtSize(iconFile, location.iIcon, 256);
                        if (candidate != IntPtr.Zero)
                        {
                            if (IsUsableIcon(candidate))
                            {
                                hIcon = candidate;
                                ownsIcon = true;
                            }
                            else
                            {
                                Native.DestroyIcon(candidate);
                            }
                        }
                    }
                }

                if (hIcon == IntPtr.Zero)
                {
                    var info = new Native.SHFILEINFO();
                    if (Native.SHGetFileInfo(path, 0, ref info, size, Native.SHGFI_SYSICONINDEX | Native.SHGFI_LARGEICON) != IntPtr.Zero
                        && info.iIcon >= 0)
                    {
                        hIcon = GetBestIcon(info.iIcon);
                        ownsIcon = hIcon != IntPtr.Zero;
                    }

                    if (hIcon == IntPtr.Zero)
                    {
                        info = new Native.SHFILEINFO();
                        if (Native.SHGetFileInfo(path, 0, ref info, size, Native.SHGFI_ICON | Native.SHGFI_LARGEICON) != IntPtr.Zero
                            && info.hIcon != IntPtr.Zero)
                        {
                            hIcon = info.hIcon;
                            ownsIcon = true;
                        }
                    }
                }
            }

            if (hIcon == IntPtr.Zero) return null;

            using (Icon icon = (Icon)Icon.FromHandle(hIcon).Clone())
            using (Bitmap bitmap = icon.ToBitmap())
            {
                string temp = destination + "." + Environment.ProcessId.ToString() + ".tmp";
                bitmap.Save(temp, ImageFormat.Png);
                File.Move(temp, destination, overwrite: true);
            }
            return destination;
        }
        catch (Exception ex)
        {
            Log.Error($"Icon extraction failed for {source}.", ex);
            return null;
        }
        finally
        {
            if (ownsIcon && hIcon != IntPtr.Zero) Native.DestroyIcon(hIcon);
        }
    }
}
