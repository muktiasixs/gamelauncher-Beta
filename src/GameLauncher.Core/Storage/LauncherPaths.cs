using System.Security.Cryptography;
using System.Text;

namespace GameLauncher.Core.Storage;

public sealed class LauncherPaths
{
    public string LibraryRoot { get; }
    public string DataDirectory { get; }
    public bool IsFallback { get; }
    public string MetaDirectory => Path.Combine(DataDirectory, "meta");
    public string CoversDirectory => Path.Combine(DataDirectory, "covers");
    public string ThumbsDirectory => Path.Combine(DataDirectory, "thumbs");
    public string IconsDirectory => Path.Combine(DataDirectory, "icons");
    public string ScreenshotsDirectory => Path.Combine(DataDirectory, "screenshots");
    public string IndexPath => Path.Combine(DataDirectory, "index.json");
    public string ConfigPath => Path.Combine(DataDirectory, "config.json");

    private LauncherPaths(string libraryRoot, string dataDirectory, bool isFallback)
    {
        LibraryRoot = libraryRoot;
        DataDirectory = dataDirectory;
        IsFallback = isFallback;
    }

    public static LauncherPaths Resolve(string libraryRoot, Func<string, bool>? canWriteDirectory = null)
    {
        var root = Path.TrimEndingDirectorySeparator(Path.GetFullPath(libraryRoot));
        var preferred = Path.Combine(root, "mygamelauncher");
        var probe = canWriteDirectory ?? CanWrite;

        if (probe(preferred))
            return new LauncherPaths(root, preferred, isFallback: false);

        var hash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(root.ToLowerInvariant())))
            .ToLowerInvariant()[..12];
        var fallback = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "GameLauncher",
            "libraries",
            hash);

        return new LauncherPaths(root, fallback, isFallback: true);
    }

    private static bool CanWrite(string directory)
    {
        try
        {
            Directory.CreateDirectory(directory);
            var probe = Path.Combine(directory, $".write-test-{Guid.NewGuid():N}");
            File.WriteAllText(probe, "x");
            File.Delete(probe);
            return true;
        }
        catch (IOException)
        {
            return false;
        }
        catch (UnauthorizedAccessException)
        {
            return false;
        }
    }
}
