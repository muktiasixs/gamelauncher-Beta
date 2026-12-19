namespace GameLauncher.Core.Scanning;

public static class ExecutablePicker
{
    private static readonly string[] JunkTokens =
    {
        "crash", "report", "setup", "install", "unins", "vcredist", "dxsetup", "dotnet",
        "unitycrashhandler", "helper", "notification", "config"
    };

    private static readonly HashSet<string> JunkDirectories = new(StringComparer.OrdinalIgnoreCase)
    {
        "redist", "_commonredist", "monobleedingedge", "dotnet", "directx", "vcredist", "support"
    };

    public static bool IsJunkFileName(string fileName)
    {
        var name = Path.GetFileNameWithoutExtension(fileName);
        return JunkTokens.Any(token => name.Contains(token, StringComparison.OrdinalIgnoreCase));
    }

    public static ExecutableCandidate? Pick(string directoryName, IReadOnlyList<ExecutableCandidate> candidates)
    {
        var folder = Normalize(directoryName);

        return candidates
            .Where(candidate => !IsJunkFileName(candidate.FileName))
            .Select(candidate => (Candidate: candidate, Score: Score(folder, candidate)))
            .OrderByDescending(x => x.Score)
            .ThenByDescending(x => x.Candidate.SizeBytes)
            .ThenBy(x => x.Candidate.RelativePath, StringComparer.Ordinal)
            .Select(x => x.Candidate)
            .FirstOrDefault();
    }

    private static int Score(string folder, ExecutableCandidate candidate)
    {
        var name = Normalize(Path.GetFileNameWithoutExtension(candidate.FileName));
        var score = 0;

        if (name == "startup") score += 100;
        else if (name.Length > 0 && name == folder) score += 100;
        else if (name.Length > 0 && folder.Length > 0 &&
                 (name.Contains(folder, StringComparison.Ordinal) || folder.Contains(name, StringComparison.Ordinal)))
            score += 60;

        score += (int)Math.Min(40, candidate.SizeBytes / 5_000_000);

        if (HasJunkSegment(candidate.RelativePath)) score -= 50;

        return score;
    }

    private static bool HasJunkSegment(string relativePath) =>
        relativePath
            .Split('/', '\\')
            .SkipLast(1)
            .Any(segment => JunkDirectories.Contains(segment));

    private static string Normalize(string value) =>
        value.Replace(" ", "", StringComparison.Ordinal)
            .Replace("_", "", StringComparison.Ordinal)
            .ToLowerInvariant();
}
