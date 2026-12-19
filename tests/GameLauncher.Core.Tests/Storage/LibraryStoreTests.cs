using GameLauncher.Core.Models;
using GameLauncher.Core.Platform;
using GameLauncher.Core.Storage;

namespace GameLauncher.Core.Tests.Storage;

public sealed class LibraryStoreTests
{
    [Fact]
    public async Task Game_entry_exposes_absolute_game_directory()
    {
        using var lib = new TempLibrary();
        lib.CreateFile("GameA/GameA.exe");

        var store = await LibraryStore.OpenAsync(lib.Root);

        Assert.Equal(Path.Combine(lib.Root, "GameA"), store.Games[0].GameDirectory);
    }

    [Fact]
    public async Task Open_assigns_ids_and_persists_index_and_metadata()
    {
        using var lib = new TempLibrary();
        lib.CreateFile(@"GameA\GameA.exe");
        lib.CreateFile(@"GameB\GameB.exe");

        var store = await LibraryStore.OpenAsync(lib.Root);

        Assert.Equal(2, store.Games.Count);
        Assert.All(store.Games, g => Assert.True(Guid.TryParse(g.Id, out _)));
        Assert.Contains("\"Entries\"", await File.ReadAllTextAsync(store.Paths.IndexPath));
        Assert.Equal(2, (await new MetadataStore(store.Paths.MetaDirectory).LoadAllAsync()).Count);
    }

    [Fact]
    public async Task Reopen_reuses_ids_for_same_paths()
    {
        using var lib = new TempLibrary();
        lib.CreateFile(@"GameA\GameA.exe");
        var first = await LibraryStore.OpenAsync(lib.Root);
        var id = first.Games[0].Id;

        var second = await LibraryStore.OpenAsync(lib.Root);

        Assert.Equal(id, second.Games[0].Id);
    }

    [Fact]
    public async Task Migrates_legacy_absolute_favorites_into_metadata()
    {
        using var lib = new TempLibrary();
        var exe = lib.CreateFile(@"GameA\GameA.exe");
        var data = Path.Combine(lib.Root, "mygamelauncher");
        Directory.CreateDirectory(data);
        await File.WriteAllTextAsync(Path.Combine(data, "config.json"),
            $$"""{"LastFolderPath":"{{lib.Root.Replace("\\", "\\\\")}}","BgPath":"","Favorites":["{{exe.Replace("\\", "\\\\")}}"]}""");

        var store = await LibraryStore.OpenAsync(lib.Root);
        var reloaded = await LibraryStore.OpenAsync(lib.Root);
        var json = await File.ReadAllTextAsync(store.Paths.ConfigPath);

        Assert.True(reloaded.Games[0].Favorite);
        Assert.DoesNotContain("\"Favorites\"", json);
        Assert.Equal(store.Games[0].Id, reloaded.Games[0].Id);
    }

    [Fact]
    public async Task Falls_back_when_library_is_not_writable()
    {
        using var lib = new TempLibrary();
        lib.CreateFile(@"GameA\GameA.exe");
        var paths = LauncherPaths.Resolve(lib.Root, _ => false);

        var store = await LibraryStore.OpenAsync(lib.Root, paths);
        try
        {
            Assert.True(store.Paths.IsFallback);
            Assert.Single(store.Games);
            Assert.True(File.Exists(store.Paths.ConfigPath));
        }
        finally
        {
            if (Directory.Exists(store.Paths.DataDirectory))
                Directory.Delete(store.Paths.DataDirectory, recursive: true);
        }
    }

    [Fact]
    public async Task Multiple_executables_in_one_folder_collapse_to_one_game()
    {
        using var lib = new TempLibrary();
        lib.CreateFile(@"GameA\launcher.exe");
        lib.CreateFile(@"GameA\game.exe");

        var first = await LibraryStore.OpenAsync(lib.Root);
        var second = await LibraryStore.OpenAsync(lib.Root);

        var game = Assert.Single(first.Games);
        Assert.Equal("GameA", game.Title);
        Assert.Equal("GameA/game.exe", game.RelativePath);
        Assert.Equal(game.Id, Assert.Single(second.Games).Id);
    }

    [Fact]
    public async Task Edits_persist_and_games_stay_sorted_by_title()
    {
        using var lib = new TempLibrary();
        lib.CreateFile(@"Zeta\Zeta.exe");
        lib.CreateFile(@"Alpha\Alpha.exe");
        var store = await LibraryStore.OpenAsync(lib.Root);
        var zeta = store.Games.Single(g => g.Title == "Zeta");

        await store.SetFavoriteAsync(zeta.Id, true);
        await store.SetCategoryAsync(zeta.Id, "RPG");
        await store.SetTitleAsync(zeta.Id, "Aardvark");
        await store.MarkPlayedAsync(zeta.Id);
        var reopened = await LibraryStore.OpenAsync(lib.Root);

        Assert.Equal(new[] { "Aardvark", "Alpha" }, reopened.Games.Select(g => g.Title));
        var edited = reopened.Games[0];
        Assert.True(edited.Favorite);
        Assert.Equal("RPG", edited.Category);
        Assert.NotNull(edited.LastPlayedUtc);
    }

    [Fact]
    public async Task Counts_top_folder_and_selects_unity_player_even_with_crash_in_title()
    {
        using var lib = new TempLibrary();
        lib.CreateFile(@"Pack\bin\CrashRace.exe", "123");
        lib.CreateFile(@"Pack\bin\CrashRace_Data\level", "12345");
        lib.CreateFile(@"Pack\bin\UnityPlayer.dll", "12");
        lib.CreateFile(@"Pack\bin\Other.exe", "123456");
        lib.CreateFile(@"Pack\readme.txt", "1234");
        lib.CreateFile(@"Other\Other.exe", "12345678");
        var store = await LibraryStore.OpenAsync(lib.Root);
        var game = Assert.Single(store.Games, g => g.Title == "Pack");
        Assert.EndsWith("CrashRace.exe", game.AbsolutePath);
        Assert.Equal(20, game.SizeBytes);
        Assert.Equal(8,store.Games.Single(g => g.Title=="Other").SizeBytes);
    }

    [Fact]
    public async Task Reports_file_size_and_cover_presence()
    {
        using var lib = new TempLibrary();
        lib.CreateFile(@"GameA\GameA.exe", new string('x', 128));

        var store = await LibraryStore.OpenAsync(lib.Root);
        var id = store.Games[0].Id;

        Assert.Equal(128, store.Games[0].SizeBytes);
        Assert.False(store.Games[0].HasCover);
        Assert.Equal(Path.Combine(store.Paths.CoversDirectory, id + ".jpg"), store.Games[0].CoverPath);
        Assert.Equal(Path.Combine(store.Paths.ThumbsDirectory, id + ".jpg"), store.Games[0].ThumbPath);

        await File.WriteAllBytesAsync(store.Games[0].ThumbPath!, new byte[] { 1 });

        var reopened = await LibraryStore.OpenAsync(lib.Root);
        Assert.True(reopened.Games[0].HasCover);
        Assert.Equal(128, reopened.Games[0].SizeBytes);
    }

    [Fact]
    public async Task Chosen_exe_is_saved_and_reused_after_reopen()
    {
        using var lib = new TempLibrary();
        var a = lib.CreateFile(@"GameA\a.exe", "x");
        lib.CreateFile(@"GameA\game.exe", new string('x', 4096));

        var store = await LibraryStore.OpenAsync(lib.Root);
        var game = Assert.Single(store.Games);
        Assert.Equal("GameA/game.exe", game.RelativePath);

        await store.SetExeAsync(game.Id, a);

        Assert.Equal(a, Assert.Single(store.Games).AbsolutePath);
        var reopened = await LibraryStore.OpenAsync(lib.Root);
        Assert.Equal(a, Assert.Single(reopened.Games).AbsolutePath);
    }

    [Fact]
    public async Task Manual_exe_inside_subfolder_survives_reopen()
    {
        using var lib = new TempLibrary();
        lib.CreateFile(@"GameA\GameA.exe");
        var nested = lib.CreateFile(@"GameA\Sub\Tool.exe", new string('x', 1024));

        var store = await LibraryStore.OpenAsync(lib.Root);
        var game = Assert.Single(store.Games);
        await store.SetExeAsync(game.Id, nested);

        var reopened = await LibraryStore.OpenAsync(lib.Root);
        Assert.Equal(nested, Assert.Single(reopened.Games).AbsolutePath);
    }

    [Fact]
    public async Task SetExe_rejects_paths_outside_library()
    {
        using var lib = new TempLibrary();
        using var other = new TempLibrary();
        lib.CreateFile(@"GameA\GameA.exe");
        var outside = other.CreateFile(@"Foreign\Foreign.exe");

        var store = await LibraryStore.OpenAsync(lib.Root);
        var game = Assert.Single(store.Games);

        await Assert.ThrowsAsync<ArgumentException>(() => store.SetExeAsync(game.Id, outside));
        Assert.Equal("GameA/GameA.exe", Assert.Single(store.Games).RelativePath);
    }

    [Fact]
    public async Task Icon_bytes_are_cached_once_per_game()
    {
        using var lib = new TempLibrary();
        lib.CreateFile(@"GameA\GameA.exe");
        var first = new FakeIcons();

        var store = await LibraryStore.OpenAsync(lib.Root, iconExtractor: first);
        var game = Assert.Single(store.Games);

        Assert.Equal(1, first.Calls);
        Assert.True(game.HasIcon);
        Assert.Equal(Path.Combine(store.Paths.IconsDirectory, game.Id + ".png"), game.IconPath);
        Assert.True(File.Exists(game.IconPath));

        var second = new FakeIcons();
        var reopened = await LibraryStore.OpenAsync(lib.Root, iconExtractor: second);

        Assert.Equal(0, second.Calls);
        Assert.True(Assert.Single(reopened.Games).HasIcon);
    }

    [Fact]
    public async Task Screenshot_write_sets_flag_and_path_for_root_level_game()
    {
        using var lib = new TempLibrary();
        lib.CreateFile("Root.exe");
        var store = await LibraryStore.OpenAsync(lib.Root);
        var game = Assert.Single(store.Games);
        var bytes = new byte[] { 0x89, 0x50, 0x4E, 0x47 };

        await store.SetScreenshotAsync(game.Id, bytes);

        Assert.True(Assert.Single(store.Games).HasScreenshot);
        var path = Path.Combine(store.Paths.ScreenshotsDirectory, game.Id + ".webp");
        Assert.True(File.Exists(path));
        Assert.Equal(bytes, await File.ReadAllBytesAsync(path));

        var reopened = await LibraryStore.OpenAsync(lib.Root);
        Assert.True(Assert.Single(reopened.Games).HasScreenshot);
    }

    [Fact]
    public async Task Screenshot_is_saved_in_game_folder_and_reloaded()
    {
        using var lib = new TempLibrary();
        lib.CreateFile("Game A/Game A.exe");
        var store = await LibraryStore.OpenAsync(lib.Root);
        var id = store.Games[0].Id;

        await store.SetScreenshotAsync(id, new byte[] { 1, 2, 3 });

        var expected = Path.Combine(lib.Root, "Game A", "screenshot.webp");
        Assert.True(File.Exists(expected));
        var reopened = await LibraryStore.OpenAsync(lib.Root);
        Assert.Equal(expected, reopened.Games[0].ScreenshotPath);
        Assert.True(reopened.Games[0].HasScreenshot);
    }

    [Fact]
    public async Task Screenshot_falls_back_to_data_directory_for_root_level_game()
    {
        using var lib = new TempLibrary();
        lib.CreateFile("Root.exe");
        var store = await LibraryStore.OpenAsync(lib.Root);

        await store.SetScreenshotAsync(store.Games[0].Id, new byte[] { 1, 2, 3 });

        Assert.True(store.Games[0].HasScreenshot);
        Assert.StartsWith(store.Paths.ScreenshotsDirectory, store.Games[0].ScreenshotPath);
    }

    [Fact]
    public async Task Screenshot_overwrites_the_same_file_and_keeps_metadata_path()
    {
        using var lib = new TempLibrary();
        lib.CreateFile("GameA/GameA.exe");
        var store = await LibraryStore.OpenAsync(lib.Root);
        var id = store.Games[0].Id;

        await store.SetScreenshotAsync(id, new byte[] { 1 });
        await store.SetScreenshotAsync(id, new byte[] { 2, 3 });

        var file = Path.Combine(lib.Root, "GameA", "screenshot.webp");
        Assert.Equal(new byte[] { 2, 3 }, await File.ReadAllBytesAsync(file));
        Assert.Single(Directory.GetFiles(Path.Combine(lib.Root, "GameA"), "screenshot.webp"));
    }

    [Fact]
    public async Task Legacy_data_screenshot_still_loads()
    {
        using var lib = new TempLibrary();
        lib.CreateFile("GameA/GameA.exe");
        var store = await LibraryStore.OpenAsync(lib.Root);
        var id = store.Games[0].Id;
        var legacy = Path.Combine(store.Paths.ScreenshotsDirectory, id + ".png");
        Directory.CreateDirectory(Path.GetDirectoryName(legacy)!);
        await File.WriteAllBytesAsync(legacy, new byte[] { 9 });

        var reopened = await LibraryStore.OpenAsync(lib.Root);

        Assert.Equal(legacy, reopened.Games[0].ScreenshotPath);
        Assert.True(reopened.Games[0].HasScreenshot);
    }

    [Fact]
    public async Task Shortcut_screenshot_uses_data_directory()
    {
        using var lib = new TempLibrary();
        lib.CreateFile("Links/My Game.lnk");
        var store = await LibraryStore.OpenAsync(lib.Root);

        await store.SetScreenshotAsync(store.Games[0].Id, new byte[] { 1 });

        Assert.StartsWith(store.Paths.ScreenshotsDirectory, store.Games[0].ScreenshotPath);
    }

    [Fact]
    public async Task Non_ascii_game_folder_round_trips()
    {
        using var lib = new TempLibrary();
        lib.CreateFile("ゲーム/ゲーム.exe");
        var store = await LibraryStore.OpenAsync(lib.Root);

        await store.SetScreenshotAsync(store.Games[0].Id, new byte[] { 1 });

        var expected = Path.Combine(lib.Root, "ゲーム", "screenshot.webp");
        var reopened = await LibraryStore.OpenAsync(lib.Root);
        Assert.Equal(expected, reopened.Games[0].ScreenshotPath);
    }

    [Fact]
    public async Task Unwritable_game_folder_uses_data_directory()
    {
        using var lib = new TempLibrary();
        lib.CreateFile("GameA/GameA.exe");
        var store = await LibraryStore.OpenAsync(lib.Root, canWriteDirectory: _ => false);

        await store.SetScreenshotAsync(store.Games[0].Id, new byte[] { 1 });

        Assert.StartsWith(store.Paths.ScreenshotsDirectory, store.Games[0].ScreenshotPath);
        Assert.False(File.Exists(Path.Combine(lib.Root, "GameA", "screenshot.webp")));
    }

    [Fact]
    public async Task Icon_failure_keeps_game_listed()
    {
        using var lib = new TempLibrary();
        lib.CreateFile(@"GameA\GameA.exe");
        var icons = new FakeIcons { Fail = true };

        var store = await LibraryStore.OpenAsync(lib.Root, iconExtractor: icons);

        var game = Assert.Single(store.Games);
        Assert.False(game.HasIcon);
    }

    private sealed class FakeIcons : IIconExtractor
    {
        private static readonly byte[] Png = { 0x89, 0x50, 0x4E, 0x47 };

        public int Calls { get; private set; }
        public bool Fail { get; init; }

        public byte[]? ExtractPng(string exePath)
        {
            Calls++;
            return Fail ? null : Png;
        }
    }
}
