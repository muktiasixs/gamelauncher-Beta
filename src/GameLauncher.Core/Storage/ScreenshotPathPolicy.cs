namespace GameLauncher.Core.Storage;

public sealed record ScreenshotLocation(string AbsolutePath, string? RelativePath);

public static class ScreenshotPathPolicy
{
    public static ScreenshotLocation Choose(
        string libraryRoot,
        string? gameDirectory,
        string dataScreenshotsDirectory,
        string id,
        Func<string, bool>? canWrite = null)
    {
        var root = Path.TrimEndingDirectorySeparator(Path.GetFullPath(libraryRoot));
        var dataPath = Path.Combine(dataScreenshotsDirectory, id + ".webp");

        if (!string.IsNullOrWhiteSpace(gameDirectory))
        {
            var game = Path.TrimEndingDirectorySeparator(Path.GetFullPath(gameDirectory));
            var isGameFolder = !string.Equals(game, root, StringComparison.OrdinalIgnoreCase);
            var isInside = game.StartsWith(root + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase);

            if (isGameFolder && isInside && Directory.Exists(game) &&
                (canWrite ?? CanWriteToFolder)(game))
            {
                var path = Path.Combine(game, "screenshot.webp");
                var relative = Path.GetRelativePath(root, path).Replace('\\', '/');
                return new ScreenshotLocation(path, relative);
            }
        }

        return new ScreenshotLocation(dataPath, null);
    }

    private static bool CanWriteToFolder(string directory)
    {
        try
        {
            Directory.CreateDirectory(directory);
            var probe = Path.Combine(directory, ".write-test-" + Guid.NewGuid().ToString("N"));
            File.WriteAllBytes(probe, Array.Empty<byte>());
            File.Delete(probe);
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }
}
