namespace GameLauncher.Core.Models;

public sealed record GameMetadata
{
    public required string Id { get; init; }
    public required string RelativePath { get; set; }
    public required string Title { get; set; }
    public string? Exe { get; set; }
    public bool ExePinned { get; set; }
    public string? Category { get; set; }
    public int CoverVersion { get; set; }
    public DateTimeOffset? LastPlayedUtc { get; set; }
    public required DateTimeOffset AddedUtc { get; init; }
    public bool Favorite { get; set; }
    public string? Screenshot { get; set; }
}
