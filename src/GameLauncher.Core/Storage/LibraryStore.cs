using GameLauncher.Core.Models;
using GameLauncher.Core.Platform;
using GameLauncher.Core.Scanning;

namespace GameLauncher.Core.Storage;

public sealed class LibraryStore
{
    private readonly Dictionary<string, GameMetadata> _metadata = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, string> _absolutePaths = new(StringComparer.OrdinalIgnoreCase);
    private readonly IIconExtractor? _iconExtractor;
    private readonly Func<string, bool>? _canWriteDirectory;
    private GameIndex _index = new();

    public LauncherPaths Paths { get; }
    public LauncherConfig Config { get; private set; } = new();
    public IReadOnlyList<GameEntry> Games { get; private set; } = Array.Empty<GameEntry>();

    private LibraryStore(
        LauncherPaths paths,
        IIconExtractor? iconExtractor,
        Func<string, bool>? canWriteDirectory)
    {
        Paths = paths;
        _iconExtractor = iconExtractor;
        _canWriteDirectory = canWriteDirectory;
    }

    public static async Task<LibraryStore> OpenAsync(
        string libraryRoot,
        LauncherPaths? paths = null,
        IIconExtractor? iconExtractor = null,
        Func<string, bool>? canWriteDirectory = null,
        CancellationToken ct = default)
    {
        if (!Directory.Exists(libraryRoot))
            throw new DirectoryNotFoundException($"Library folder not found: {libraryRoot}");

        var store = new LibraryStore(
            paths ?? LauncherPaths.Resolve(libraryRoot),
            iconExtractor,
            canWriteDirectory);
        await store.ReloadAsync(ct);
        return store;
    }

    public async Task ReloadAsync(CancellationToken ct = default)
    {
        Directory.CreateDirectory(Paths.MetaDirectory);
        Directory.CreateDirectory(Paths.CoversDirectory);
        Directory.CreateDirectory(Paths.ThumbsDirectory);
        Directory.CreateDirectory(Paths.IconsDirectory);
        Directory.CreateDirectory(Paths.ScreenshotsDirectory);

        var configStore = new ConfigStore(Paths.DataDirectory);
        var loadedConfig = await configStore.LoadAsync(ct);
        var configChanged = !string.Equals(
            loadedConfig.Config.LastFolderPath, Paths.LibraryRoot, StringComparison.OrdinalIgnoreCase);
        Config = loadedConfig.Config;
        Config.LastFolderPath = Paths.LibraryRoot;
        if (configChanged || loadedConfig.LegacyFavoritePaths.Count > 0)
            await configStore.SaveAsync(Config, ct);

        _index = await GameIndex.LoadAsync(Paths.IndexPath, ct);

        var metadataStore = new MetadataStore(Paths.MetaDirectory);
        _metadata.Clear();
        foreach (var metadata in await metadataStore.LoadAllAsync(ct))
            _metadata[metadata.Id] = metadata;

        var preferred = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase);
        foreach (var metadata in _metadata.Values)
        {
            if (!metadata.ExePinned) continue;

            var exe = metadata.Exe ?? metadata.RelativePath;
            if (string.IsNullOrWhiteSpace(exe) ||
                !exe.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
                continue;

            var directory = RelativeDirectory(exe);
            while (directory.Length > 0)
            {
                preferred[directory] = exe;
                directory = RelativeDirectory(directory);
            }
        }

        var scanned = await Task.Run(() => new GameScanner(ScanRules.Default).Scan(
            Paths.LibraryRoot,
            directory => preferred.TryGetValue(directory, out var exe) ? exe : null,
            ct), ct);
        var sizes = await Task.Run(() => MeasureGames(scanned, ct), ct);

        var changed = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        _absolutePaths.Clear();

        foreach (var game in scanned)
        {
            var id = _index.FindId(game.RelativePath);
            if (id is null)
            {
                id = Guid.NewGuid().ToString("D");
                _index.Set(game.RelativePath, id);
            }

            _absolutePaths[id] = game.AbsolutePath;

            if (!_metadata.TryGetValue(id, out var metadata))
            {
                _metadata[id] = new GameMetadata
                {
                    Id = id,
                    RelativePath = game.RelativePath,
                    Title = game.Title,
                    Exe = game.Kind == GameKind.Executable ? game.RelativePath : null,
                    AddedUtc = DateTimeOffset.UtcNow
                };
                changed.Add(id);
            }
            else
            {
                var exe = game.Kind == GameKind.Executable ? game.RelativePath : null;
                if (!string.Equals(metadata.Exe, exe, StringComparison.Ordinal))
                {
                    metadata.Exe = exe;
                    changed.Add(id);
                }

                if (!string.Equals(metadata.RelativePath, game.RelativePath, StringComparison.Ordinal))
                {
                    metadata.RelativePath = game.RelativePath;
                    changed.Add(id);
                }
            }
        }

        foreach (var favorite in loadedConfig.LegacyFavoritePaths)
        {
            string relative;
            try
            {
                relative = Path.GetRelativePath(Paths.LibraryRoot, Path.GetFullPath(favorite))
                    .Replace('\\', '/');
            }
            catch (Exception ex) when (ex is ArgumentException or NotSupportedException or PathTooLongException)
            {
                continue;
            }

            if (relative.StartsWith("..", StringComparison.Ordinal)) continue;

            var id = _index.FindId(relative);
            if (id is null || !_metadata.TryGetValue(id, out var metadata) || metadata.Favorite) continue;

            metadata.Favorite = true;
            changed.Add(id);
        }

        await _index.SaveAsync(Paths.IndexPath, ct);
        foreach (var id in changed)
            await metadataStore.SaveAsync(_metadata[id], ct);

        if (_iconExtractor is not null)
        {
            foreach (var game in scanned)
            {
                ct.ThrowIfCancellationRequested();
                var id = _index.FindId(game.RelativePath);
                if (id is null || game.Kind != GameKind.Executable) continue;
                if (!_absolutePaths.TryGetValue(id, out var exePath)) continue;

                var iconPath = Path.Combine(Paths.IconsDirectory, id + ".png");
                if (File.Exists(iconPath)) continue;

                var bytes = _iconExtractor.ExtractPng(exePath);
                if (bytes is null) continue;

                try { WriteAtomic(iconPath, bytes); }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
            }
        }

        BuildGames(scanned, sizes);
    }

    public async Task SetExeAsync(string id, string absoluteExePath, CancellationToken ct = default)
    {
        if (!File.Exists(absoluteExePath))
            throw new ArgumentException("Executable not found.", nameof(absoluteExePath));

        var root = Path.TrimEndingDirectorySeparator(Path.GetFullPath(Paths.LibraryRoot));
        var full = Path.GetFullPath(absoluteExePath);
        if (!full.StartsWith(root + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
            throw new ArgumentException("Executable must be inside the library.", nameof(absoluteExePath));

        if (!_metadata.TryGetValue(id, out var metadata))
            throw new ArgumentException("Unknown game id.", nameof(id));

        var relative = Path.GetRelativePath(root, full).Replace('\\', '/');
        _index.Remove(metadata.RelativePath);
        _index.Set(relative, id);
        metadata.Exe = relative;
        metadata.ExePinned = true;
        metadata.RelativePath = relative;

        await new MetadataStore(Paths.MetaDirectory).SaveAsync(metadata, ct);
        await _index.SaveAsync(Paths.IndexPath, ct);

        _absolutePaths[id] = full;
        var iconPath = Path.Combine(Paths.IconsDirectory, id + ".png");
        try { if (File.Exists(iconPath)) File.Delete(iconPath); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }

        var hasIcon = false;
        if (_iconExtractor is not null)
        {
            var bytes = _iconExtractor.ExtractPng(full);
            if (bytes is not null)
            {
                try
                {
                    WriteAtomic(iconPath, bytes);
                    hasIcon = true;
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
            }
        }

        var entries = Games.ToList();
        var position = entries.FindIndex(g => g.Id == id);
        if (position >= 0)
        {
            entries[position] = entries[position] with
            {
                AbsolutePath = full,
                RelativePath = relative,
                IconPath = iconPath,
                HasIcon = hasIcon
            };
            Games = Sort(entries);
        }
    }

    public async Task SetScreenshotAsync(string id, byte[] webpBytes, CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();

        var entry = Games.FirstOrDefault(game => game.Id == id);
        var location = ScreenshotPathPolicy.Choose(
            Paths.LibraryRoot,
            entry?.GameDirectory,
            Paths.ScreenshotsDirectory,
            id,
            _canWriteDirectory);

        try
        {
            WriteAtomic(location.AbsolutePath, webpBytes);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            location = ScreenshotPathPolicy.Choose(
                Paths.LibraryRoot,
                null,
                Paths.ScreenshotsDirectory,
                id,
                canWrite: null);
            WriteAtomic(location.AbsolutePath, webpBytes);
        }

        if (_metadata.TryGetValue(id, out var metadata))
        {
            metadata.Screenshot = location.RelativePath;
            await new MetadataStore(Paths.MetaDirectory).SaveAsync(metadata, ct);
        }

        var entries = Games.ToList();
        var position = entries.FindIndex(game => game.Id == id);
        if (position >= 0)
        {
            entries[position] = entries[position] with
            {
                ScreenshotPath = location.AbsolutePath,
                HasScreenshot = true
            };
            Games = Sort(entries);
        }
    }

    private static void WriteAtomic(string path, byte[] bytes)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        var temp = path + ".tmp";
        File.WriteAllBytes(temp, bytes);
        File.Move(temp, path, overwrite: true);
    }

    private static string RelativeDirectory(string relativePath)
    {
        var directory = Path.GetDirectoryName(relativePath.Replace('/', Path.DirectorySeparatorChar));
        return string.IsNullOrEmpty(directory) ? "" : directory.Replace('\\', '/');
    }

    public Task SetFavoriteAsync(string id, bool favorite, CancellationToken ct = default) =>
        UpdateAsync(id, m => m.Favorite = favorite, ct);

    public Task SetCategoryAsync(string id, string? category, CancellationToken ct = default) =>
        UpdateAsync(id, m => m.Category = string.IsNullOrWhiteSpace(category) ? null : category, ct);

    public Task SetTitleAsync(string id, string title, CancellationToken ct = default) =>
        UpdateAsync(id, m => m.Title = title, ct);

    public Task MarkPlayedAsync(string id, CancellationToken ct = default) =>
        UpdateAsync(id, m => m.LastPlayedUtc = DateTimeOffset.UtcNow, ct);

    private async Task UpdateAsync(string id, Action<GameMetadata> mutate, CancellationToken ct)
    {
        if (!_metadata.TryGetValue(id, out var metadata)) return;

        mutate(metadata);
        await new MetadataStore(Paths.MetaDirectory).SaveAsync(metadata, ct);

        var entries = Games.ToList();
        var position = entries.FindIndex(g => g.Id == id);
        if (position >= 0)
        {
            entries[position] = entries[position] with
            {
                Title = metadata.Title,
                Category = metadata.Category,
                Favorite = metadata.Favorite,
                LastPlayedUtc = metadata.LastPlayedUtc
            };
            Games = Sort(entries);
        }
    }

    private Dictionary<string,long?> MeasureGames(IReadOnlyList<ScannedGame> scanned, CancellationToken ct)
    {
        var sizes = new Dictionary<string,long?>(StringComparer.OrdinalIgnoreCase);
        var options = new EnumerationOptions {
            RecurseSubdirectories = true, IgnoreInaccessible = false,
            AttributesToSkip = FileAttributes.ReparsePoint
        };
        foreach (var game in scanned)
        {
            ct.ThrowIfCancellationRequested();
            var separator = game.RelativePath.IndexOf('/');
            var key = separator < 0 ? game.RelativePath : game.RelativePath[..separator];
            if (sizes.ContainsKey(key)) continue;
            try
            {
                if (separator < 0)
                {
                    sizes[key] = new FileInfo(game.AbsolutePath).Length;
                    continue;
                }
                long bytes = 0;
                var folder = new DirectoryInfo(Path.Combine(Paths.LibraryRoot, key));
                foreach (var file in folder.EnumerateFiles("*", options))
                {
                    ct.ThrowIfCancellationRequested();
                    bytes += file.Length;
                }
                sizes[key] = bytes;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                sizes[key] = null;
            }
        }
        return sizes;
    }

    private void BuildGames(IReadOnlyList<ScannedGame> scanned, Dictionary<string,long?> sizes)
    {
        var entries = new List<GameEntry>();
        foreach (var game in scanned)
        {
            var id = _index.FindId(game.RelativePath);
            if (id is null || !_metadata.TryGetValue(id, out var metadata)) continue;
            if (!_absolutePaths.TryGetValue(id, out var absolutePath)) continue;

            var coverPath = Path.Combine(Paths.CoversDirectory, id + ".jpg");
            var thumbPath = Path.Combine(Paths.ThumbsDirectory, id + ".jpg");
            var iconPath = Path.Combine(Paths.IconsDirectory, id + ".png");
            var screenshotPath = Path.Combine(Paths.ScreenshotsDirectory, id + ".webp");
            if (!File.Exists(screenshotPath) && File.Exists(Path.ChangeExtension(screenshotPath, ".png")))
                screenshotPath = Path.ChangeExtension(screenshotPath, ".png");
            if (!string.IsNullOrEmpty(metadata.Screenshot))
            {
                var candidate = Path.Combine(
                    Paths.LibraryRoot,
                    metadata.Screenshot.Replace('/', Path.DirectorySeparatorChar));
                if (File.Exists(candidate))
                    screenshotPath = candidate;
            }

            var gameDirectory = string.IsNullOrEmpty(game.GameDirectory)
                ? ""
                : Path.Combine(
                    Paths.LibraryRoot,
                    game.GameDirectory.Replace('/', Path.DirectorySeparatorChar));
            var size = sizes[game.RelativePath.Split('/', 2)[0]];

            entries.Add(new GameEntry(
                id,
                absolutePath,
                game.RelativePath,
                metadata.Title,
                metadata.Category,
                metadata.Favorite,
                metadata.AddedUtc,
                metadata.LastPlayedUtc,
                size,
                File.Exists(thumbPath) || File.Exists(coverPath),
                coverPath,
                thumbPath,
                File.Exists(iconPath),
                iconPath,
                screenshotPath,
                File.Exists(screenshotPath),
                gameDirectory));
        }

        Games = Sort(entries);
    }

    private static IReadOnlyList<GameEntry> Sort(IEnumerable<GameEntry> entries) =>
        entries
            .OrderBy(g => g.Title, StringComparer.OrdinalIgnoreCase)
            .ThenBy(g => g.RelativePath, StringComparer.Ordinal)
            .ToList();
}
