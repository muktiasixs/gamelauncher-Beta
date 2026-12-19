namespace GameLauncher.Core.Models;

public sealed record GameEntry(
    string Id,
    string AbsolutePath,
    string RelativePath,
    string Title,
    string? Category,
    bool Favorite,
    DateTimeOffset AddedUtc,
    DateTimeOffset? LastPlayedUtc,
    long? SizeBytes,
    bool HasCover = false,
    string? CoverPath = null,
    string? ThumbPath = null,
    bool HasIcon = false,
    string? IconPath = null,
    string? ScreenshotPath = null,
    bool HasScreenshot = false,
    string GameDirectory = "");
