using GameLauncher.Core.Storage;

namespace GameLauncher.Core.Tests.Storage;

public sealed class ScreenshotPathPolicyTests
{
    [Fact]
    public void Folder_game_uses_screenshot_png_in_game_folder()
    {
        using var lib = new TempLibrary();
        var game = Path.Combine(lib.Root, "Game A");
        Directory.CreateDirectory(game);

        var location = ScreenshotPathPolicy.Choose(
            lib.Root,
            game,
            Path.Combine(lib.Root, "mygamelauncher", "screenshots"),
            "id",
            _ => true);

        Assert.Equal(Path.Combine(game, "screenshot.webp"), location.AbsolutePath);
        Assert.Equal("Game A/screenshot.webp", location.RelativePath);
    }

    [Fact]
    public void Root_level_and_unwritable_games_fall_back_to_data_directory()
    {
        using var lib = new TempLibrary();
        var data = Path.Combine(lib.Root, "mygamelauncher", "screenshots");
        var game = Path.Combine(lib.Root, "Game A");
        Directory.CreateDirectory(game);

        var rootGame = ScreenshotPathPolicy.Choose(lib.Root, lib.Root, data, "id", _ => true);
        var readOnly = ScreenshotPathPolicy.Choose(lib.Root, game, data, "id", _ => false);

        Assert.Equal(Path.Combine(data, "id.webp"), rootGame.AbsolutePath);
        Assert.Null(rootGame.RelativePath);
        Assert.Equal(Path.Combine(data, "id.webp"), readOnly.AbsolutePath);
        Assert.Null(readOnly.RelativePath);
    }

    [Fact]
    public void Non_ascii_paths_are_preserved()
    {
        using var lib = new TempLibrary();
        var game = Path.Combine(lib.Root, "ゲーム");
        Directory.CreateDirectory(game);

        var location = ScreenshotPathPolicy.Choose(
            lib.Root,
            game,
            Path.Combine(lib.Root, "data"),
            "id",
            _ => true);

        Assert.EndsWith("ゲーム/screenshot.webp", location.RelativePath);
    }
}
