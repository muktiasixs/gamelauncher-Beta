using Avalonia.Media.Imaging;

namespace GameLauncher.App.Services;

public sealed class BitmapImageLoader : IImageLoader
{
    private readonly Dictionary<string, (DateTime WriteTimeUtc, Bitmap? Bitmap)> _cache =
        new(StringComparer.OrdinalIgnoreCase);
    private readonly Func<string, Bitmap?> _decode;

    public BitmapImageLoader() : this(path => new Bitmap(path))
    {
    }

    internal BitmapImageLoader(Func<string, Bitmap?> decode) => _decode = decode;

    public Bitmap? Load(string? path)
    {
        if (string.IsNullOrWhiteSpace(path)) return null;

        try
        {
            var full = Path.GetFullPath(path);
            if (!File.Exists(full)) return null;

            var writeTime = File.GetLastWriteTimeUtc(full);
            if (_cache.TryGetValue(full, out var cached) && cached.WriteTimeUtc == writeTime)
                return cached.Bitmap;

            var bitmap = _decode(full);
            _cache[full] = (writeTime, bitmap);
            return bitmap;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
        {
            return null;
        }
    }
}
