using GameLauncher.Core.Models;

namespace GameLauncher.Core.Scanning;

public sealed class GameScanner
{
    private static readonly EnumerationOptions Options = new()
    {
        RecurseSubdirectories = false,
        IgnoreInaccessible = true,
        AttributesToSkip = FileAttributes.ReparsePoint
    };

    private readonly ScanRules _rules;

    public GameScanner(ScanRules rules) => _rules = rules;

    public IReadOnlyList<ScannedGame> Scan(
        string rootPath,
        Func<string, string?>? preferredExe = null,
        CancellationToken ct = default)
    {
        if (!Directory.Exists(rootPath)) return Array.Empty<ScannedGame>();

        var root = Path.TrimEndingDirectorySeparator(Path.GetFullPath(rootPath));
        var games = new List<ScannedGame>();
        var shortcuts = new List<string>();
        var gameDirectories = new List<string>();

        Walk(root, root, isRoot: true, games, shortcuts, gameDirectories, preferredExe, ct);

        foreach (var relative in shortcuts.OrderBy(path => path, StringComparer.Ordinal))
        {
            if (IsCoveredByGame(RelativeDirectory(relative), gameDirectories)) continue;

            games.Add(new ScannedGame(
                ToAbsolutePath(root, relative),
                relative,
                Path.GetFileNameWithoutExtension(relative),
                GameKind.Shortcut));
        }

        return games;
    }

    private void Walk(
        string root,
        string directory,
        bool isRoot,
        List<ScannedGame> games,
        List<string> shortcuts,
        List<string> gameDirectories,
        Func<string, string?>? preferredExe,
        CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();

        var relativeDirectory = isRoot
            ? ""
            : Path.GetRelativePath(root, directory).Replace('\\', '/');

        var candidates = new List<ExecutableCandidate>();
        var unityPlayers = new List<ExecutableCandidate>();
        foreach (var file in Directory.EnumerateFiles(directory, "*", Options))
        {
            ct.ThrowIfCancellationRequested();

            if (!string.Equals(Path.GetExtension(file), ".exe", StringComparison.OrdinalIgnoreCase))
                continue;

            var relative = Path.GetRelativePath(root, file).Replace('\\', '/');
            var fileName = Path.GetFileName(relative);
            var unityPlayer = !isRoot && File.Exists(Path.Combine(directory, "UnityPlayer.dll"))
                && Directory.Exists(Path.Combine(directory, Path.GetFileNameWithoutExtension(fileName) + "_Data"));
            if (!unityPlayer && ExecutablePicker.IsJunkFileName(fileName)) continue;

            long size = 0;
            try { size = new FileInfo(file).Length; }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }

            var candidateFile = new ExecutableCandidate(relative, fileName, size);
            candidates.Add(candidateFile);
            if (unityPlayer) unityPlayers.Add(candidateFile);
        }

        if (candidates.Count > 0)
        {
            if (isRoot)
            {
                foreach (var candidate in candidates.OrderBy(c => c.RelativePath, StringComparer.Ordinal))
                {
                    games.Add(new ScannedGame(
                        ToAbsolutePath(root, candidate.RelativePath),
                        candidate.RelativePath,
                        Path.GetFileNameWithoutExtension(candidate.RelativePath),
                        GameKind.Executable));
                }
            }
            else
            {
                var preferred = preferredExe?.Invoke(relativeDirectory);
                var preferredCandidate = candidates.FirstOrDefault(c =>
                    preferred is not null &&
                    string.Equals(c.RelativePath, preferred, StringComparison.OrdinalIgnoreCase));

                if (preferredCandidate is null && preferred is not null &&
                    IsInside(relativeDirectory, preferred))
                {
                    var fullPath = ToAbsolutePath(root, preferred);
                    if (File.Exists(fullPath))
                    {
                        long size = 0;
                        try { size = new FileInfo(fullPath).Length; }
                        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }

                        preferredCandidate = new ExecutableCandidate(preferred, Path.GetFileName(preferred), size);
                        candidates.Add(preferredCandidate);
                    }
                }

                // Preserve explicit launchers that bootstrap the actual player.
                var chosen = preferredCandidate
                    ?? candidates.FirstOrDefault(c => c.FileName.Equals("startup.exe", StringComparison.OrdinalIgnoreCase))
                    ?? (unityPlayers.Count == 1 ? unityPlayers[0] : null)
                    ?? ExecutablePicker.Pick(Path.GetFileName(relativeDirectory), candidates);

                if (chosen is not null)
                {
                    games.Add(new ScannedGame(
                        ToAbsolutePath(root, chosen.RelativePath),
                        chosen.RelativePath,
                        BuildTitle(chosen.RelativePath),
                        GameKind.Executable,
                        TopLevelDirectory(relativeDirectory)));
                    gameDirectories.Add(relativeDirectory);
                }

                return;
            }
        }

        foreach (var file in Directory.EnumerateFiles(directory, "*", Options))
        {
            ct.ThrowIfCancellationRequested();

            var extension = Path.GetExtension(file);
            if (!extension.Equals(".lnk", StringComparison.OrdinalIgnoreCase) &&
                !extension.Equals(".url", StringComparison.OrdinalIgnoreCase))
                continue;

            shortcuts.Add(Path.GetRelativePath(root, file).Replace('\\', '/'));
        }

        foreach (var child in Directory.EnumerateDirectories(directory, "*", Options))
        {
            ct.ThrowIfCancellationRequested();

            var childName = Path.GetFileName(child);
            if (_rules.IgnoreDirectories.Contains(childName)) continue;

            Walk(root, child, isRoot: false, games, shortcuts, gameDirectories, preferredExe, ct);
        }
    }

    private static bool IsInside(string directory, string relativePath) =>
        relativePath.Replace('\\', '/')
            .StartsWith(directory + "/", StringComparison.OrdinalIgnoreCase);

    private static bool IsCoveredByGame(string directory, List<string> gameDirectories)
    {
        if (directory.Length == 0) return false;

        return gameDirectories.Any(gameDirectory =>
            string.Equals(gameDirectory, directory, StringComparison.OrdinalIgnoreCase) ||
            gameDirectory.StartsWith(directory + "/", StringComparison.OrdinalIgnoreCase));
    }

    private static string RelativeDirectory(string relativePath)
    {
        var directory = Path.GetDirectoryName(relativePath.Replace('/', Path.DirectorySeparatorChar));
        return string.IsNullOrEmpty(directory) ? "" : directory.Replace('\\', '/');
    }

    private static string TopLevelDirectory(string relativeDirectory)
    {
        var slash = relativeDirectory.IndexOf('/');
        return slash < 0 ? relativeDirectory : relativeDirectory[..slash];
    }

    private static string ToAbsolutePath(string root, string relative) =>
        Path.Combine(root, relative.Replace('/', Path.DirectorySeparatorChar));

    private static string BuildTitle(string relativePath)
    {
        var parts = relativePath.Split('/');
        return parts.Length > 1 ? parts[0] : Path.GetFileNameWithoutExtension(relativePath);
    }
}
