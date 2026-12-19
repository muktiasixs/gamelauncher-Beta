using GameLauncher.Core.Models;
using GameLauncher.Core.Scanning;

namespace GameLauncher.Core.Tests.Scanning;

public sealed class GameScannerTests
{
    [Fact]
    public void Scan_finds_one_game_per_directory_with_best_exe()
    {
        using var lib = new TempLibrary();
        lib.CreateFile(@"GameA\GameA.exe");
        lib.CreateFile(@"GameA\UnityCrashHandler64.exe");
        lib.CreateFile(@"GameB\Other.exe");

        var games = new GameScanner(ScanRules.Default).Scan(lib.Root);

        Assert.Equal(2, games.Count);
        var gameA = Assert.Single(games, g => g.Title == "GameA");
        Assert.Equal("GameA/GameA.exe", gameA.RelativePath);
        Assert.Equal(GameKind.Executable, gameA.Kind);
    }

    [Fact]
    public void Scan_keeps_games_with_words_like_bug_and_unity_in_folder()
    {
        using var lib = new TempLibrary();
        lib.CreateFile(@"Bug Fables\Bug Fables.exe");
        lib.CreateFile(@"Unity Game\Unity.exe");

        var games = new GameScanner(ScanRules.Default).Scan(lib.Root);

        Assert.Contains(games, g => g.Title == "Bug Fables");
        Assert.Contains(games, g => g.Title == "Unity Game");
    }

    [Fact]
    public void Scan_skips_ignored_directories()
    {
        using var lib = new TempLibrary();
        lib.CreateFile(@"_CommonRedist\DirectX\setup.exe");
        lib.CreateFile(@"Game\Game.exe");

        var games = new GameScanner(ScanRules.Default).Scan(lib.Root);

        var only = Assert.Single(games);
        Assert.Equal("Game/Game.exe", only.RelativePath);
    }

    [Fact]
    public void Scan_does_not_descend_into_a_game_directory()
    {
        using var lib = new TempLibrary();
        lib.CreateFile(@"GameA\GameA.exe");
        lib.CreateFile(@"GameA\Binaries\Win64\GameA-Win64-Shipping.exe", new string('x', 4096));

        var games = new GameScanner(ScanRules.Default).Scan(lib.Root);

        var only = Assert.Single(games);
        Assert.Equal("GameA/GameA.exe", only.RelativePath);
    }

    [Fact]
    public void Scan_drops_shortcuts_inside_a_game_folder()
    {
        using var lib = new TempLibrary();
        lib.CreateFile(@"GameA\GameA.exe");
        lib.CreateFile(@"GameA\SaveData\Save Data Location.lnk");

        var games = new GameScanner(ScanRules.Default).Scan(lib.Root);

        var only = Assert.Single(games);
        Assert.Equal(GameKind.Executable, only.Kind);
    }

    [Fact]
    public void Scan_honors_preferred_exe()
    {
        using var lib = new TempLibrary();
        lib.CreateFile(@"GameA\a.exe", new string('x', 4096));
        lib.CreateFile(@"GameA\game.exe", new string('x', 16));

        var games = new GameScanner(ScanRules.Default).Scan(
            lib.Root,
            dir => dir == "GameA" ? "GameA/a.exe" : null);

        var only = Assert.Single(games);
        Assert.Equal("GameA/a.exe", only.RelativePath);
    }

    [Fact]
    public void Scan_keeps_shortcuts_as_individual_games()
    {
        using var lib = new TempLibrary();
        lib.CreateFile(@"Links\My Game.lnk");
        lib.CreateFile(@"Links\Site.url");

        var games = new GameScanner(ScanRules.Default).Scan(lib.Root);

        Assert.Contains(games, g => g.Title == "My Game" && g.Kind == GameKind.Shortcut);
        Assert.Contains(games, g => g.Title == "Site" && g.Kind == GameKind.Shortcut);
    }

    [Fact]
    public void Scan_uses_top_folder_for_title_and_filename_for_root_files()
    {
        using var lib = new TempLibrary();
        lib.CreateFile(@"Deep\Nested\Game.exe");
        lib.CreateFile("Tool.exe");

        var games = new GameScanner(ScanRules.Default).Scan(lib.Root);

        Assert.Contains(games, g => g.RelativePath == "Deep/Nested/Game.exe" && g.Title == "Deep");
        Assert.Contains(games, g => g.RelativePath == "Tool.exe" && g.Title == "Tool");
    }

    [Fact]
    public void Scan_normalizes_relative_paths_and_accepts_trailing_separator()
    {
        using var lib = new TempLibrary();
        lib.CreateFile(@"GameA\GameA.exe");

        var without = new GameScanner(ScanRules.Default).Scan(lib.Root);
        var with = new GameScanner(ScanRules.Default).Scan(lib.Root + Path.DirectorySeparatorChar);

        Assert.Equal(without.Select(g => g.RelativePath), with.Select(g => g.RelativePath));
        Assert.All(without, g => Assert.DoesNotContain('\\', g.RelativePath));
    }

    [Fact]
    public void Scan_reports_top_folder_as_game_directory()
    {
        using var lib = new TempLibrary();
        lib.CreateFile("GameA/GameA.exe");

        var game = Assert.Single(new GameScanner(ScanRules.Default).Scan(lib.Root));

        Assert.Equal("GameA", game.GameDirectory);
    }

    [Fact]
    public void Scan_reports_top_level_folder_for_nested_game()
    {
        using var lib = new TempLibrary();
        lib.CreateFile("Deep/Nested/Game.exe");

        var game = Assert.Single(new GameScanner(ScanRules.Default).Scan(lib.Root));

        Assert.Equal("Deep", game.GameDirectory);
    }

    [Fact]
    public void Scan_leaves_game_directory_empty_for_root_exe_and_shortcut()
    {
        using var lib = new TempLibrary();
        lib.CreateFile("Root.exe");
        lib.CreateFile("Links/My Game.lnk");

        var games = new GameScanner(ScanRules.Default).Scan(lib.Root);

        Assert.Equal("", games.Single(g => g.Title == "Root").GameDirectory);
        Assert.Equal("", games.Single(g => g.Title == "My Game").GameDirectory);
    }

    [Fact]
    public void Scan_returns_empty_for_missing_root()
    {
        var missing = Path.Combine(Path.GetTempPath(), "gl-tests", Guid.NewGuid().ToString("N"));

        var games = new GameScanner(ScanRules.Default).Scan(missing);

        Assert.Empty(games);
    }
}
