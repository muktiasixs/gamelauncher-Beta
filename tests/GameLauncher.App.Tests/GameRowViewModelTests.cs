using GameLauncher.App.ViewModels;
using GameLauncher.Core.Models;

namespace GameLauncher.App.Tests;

public sealed class GameRowViewModelTests
{
    private static GameEntry Entry(long? size = null, DateTimeOffset? played = null) =>
        new("id", @"C:\lib\GameA\GameA.exe", "GameA/GameA.exe", "GameA", null, false,
            new DateTimeOffset(2026, 10, 1, 0, 0, 0, TimeSpan.Zero), played, size);

    [Fact]
    public void Row_shows_folder_size_and_last_played()
    {
        var row = new GameRowViewModel(
            Entry(1_500_000, new DateTimeOffset(2026, 10, 30, 0, 0, 0, TimeSpan.Zero)),
            null);

        Assert.Equal("GameA", row.FolderName);
        Assert.Equal("1.5 MB", row.SizeText);
        Assert.Equal("30/10/2026", row.LastPlayedText);
    }

    [Fact]
    public void Row_without_last_played_says_never()
    {
        Assert.Equal("Never", new GameRowViewModel(Entry(128), null).LastPlayedText);
        Assert.Equal("128 B", new GameRowViewModel(Entry(128), null).SizeText);
    }

    [Fact]
    public void Row_missing_icon_reports_placeholder()
    {
        var row = new GameRowViewModel(
            new GameEntry("id", @"C:\lib\Game A\game.exe", "Game A/game.exe", "Game A", null, false,
                DateTimeOffset.UtcNow, null, null),
            null);

        Assert.True(row.IsMissingIcon);
        Assert.Equal("GA", row.Initials);
        Assert.NotNull(row.PlaceholderBrush);
    }

    [Fact]
    public void Placeholder_color_is_deterministic_and_distinct()
    {
        var a = PlaceholderVisuals.ColorFor("Zeta");
        var b = PlaceholderVisuals.ColorFor("Zeta");
        var colors = new[] { "Alpha", "Beta", "Gamma", "Delta", "Epsilon" }
            .Select(PlaceholderVisuals.ColorFor)
            .ToList();

        Assert.Equal(a, b);
        Assert.Equal(colors.Count, colors.Distinct().Count());
    }

    [Fact]
    public void Initials_take_up_to_two_words()
    {
        Assert.Equal("HL", PlaceholderVisuals.Initials("half-life 2"));
        Assert.Equal("Z", PlaceholderVisuals.Initials("zeta"));
        Assert.Equal("?", PlaceholderVisuals.Initials("  "));
    }

    [Fact]
    public void Image_loader_returns_null_for_missing_files()
    {
        var loader = new GameLauncher.App.Services.BitmapImageLoader();

        Assert.Null(loader.Load(null));
        Assert.Null(loader.Load(Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"), "nope.jpg")));
    }
}
