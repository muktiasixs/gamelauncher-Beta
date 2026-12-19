namespace GameLauncher.Core.Scanning;

public sealed record ExecutableCandidate(string RelativePath, string FileName, long SizeBytes);
