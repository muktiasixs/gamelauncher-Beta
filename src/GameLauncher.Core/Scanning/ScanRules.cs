namespace GameLauncher.Core.Scanning;

public sealed record ScanRules(
    IReadOnlySet<string> Extensions,
    IReadOnlySet<string> IgnoreDirectories)
{
    public static ScanRules Default { get; } = new(
        new HashSet<string>(StringComparer.OrdinalIgnoreCase) { ".exe", ".lnk", ".url" },
        new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "redist", "_commonredist", "monobleedingedge", "dotnet", "directx", "vcredist", "support"
        });
}
