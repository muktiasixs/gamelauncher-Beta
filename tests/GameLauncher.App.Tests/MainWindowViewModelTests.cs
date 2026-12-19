using Avalonia.Media.Imaging;
using GameLauncher.App.Services;
using GameLauncher.App.ViewModels;
using GameLauncher.Core.Models;
using GameLauncher.Core.Platform;
using GameLauncher.Core.Storage;

namespace GameLauncher.App.Tests;

public sealed class MainWindowViewModelTests
{
    private sealed class FakeRunner : IGameRunner
    {
        public GameEntry? Launched { get; private set; }
        public Task LaunchAsync(GameEntry game, CancellationToken ct = default)
        {
            Launched = game;
            return Task.CompletedTask;
        }
    }

    private sealed class FakeShell : IGameShell
    {
        public string? Opened { get; private set; }
        public void OpenFolder(string path) => Opened = path;
    }

    private sealed class FakeImages : IImageLoader
    {
        public List<string?> Loaded { get; } = new();
        public Bitmap? Load(string? path)
        {
            Loaded.Add(path);
            return null;
        }
    }

    private sealed class FakeSettings : IAppSettings
    {
        public string? Last { get; set; }
        public List<string> Saved { get; } = new();
        public Task<string?> LoadLastLibraryAsync(CancellationToken ct = default) => Task.FromResult(Last);
        public Task SaveLastLibraryAsync(string libraryRoot, CancellationToken ct = default)
        {
            Saved.Add(libraryRoot);
            Last = libraryRoot;
            return Task.CompletedTask;
        }
    }

    private sealed class FakeIcons : IIconExtractor
    {
        public int Calls { get; private set; }
        public byte[]? ExtractPng(string exePath)
        {
            Calls++;
            return new byte[] { 0x89, 0x50, 0x4E, 0x47 };
        }
    }

    private static MainWindowViewModel Vm(FakeRunner runner, FakeSettings? settings = null) =>
        new(runner, new FakeShell(), new FakeImages(), settings ?? new FakeSettings(), new FakeIcons());

    [Fact]
    public async Task Filter_matches_path_and_restores_library()
    {
        using var lib = new TempLibrary();
        lib.CreateFile(@"Night Stroll\Night.exe");
        lib.CreateFile(@"Second\Another.exe");
        var vm = Vm(new FakeRunner());
        await vm.OpenLibraryAsync(lib.Root);
        vm.Filter(" NIGHT ");
        Assert.Single(vm.Games);
        vm.Filter("missing title");
        Assert.Empty(vm.Games);
        vm.Filter("");
        Assert.Equal(2, vm.Games.Count);
    }

    [Fact]
    public async Task Refresh_finds_new_game_and_keeps_selection()
    {
        using var lib = new TempLibrary();
        var vm = Vm(new FakeRunner());
        await vm.OpenLibraryAsync(lib.Root);
        Assert.Empty(vm.Games);
        lib.CreateFile(@"Zeta\Zeta.exe");
        await vm.RefreshLibraryAsync();
        var id = Assert.Single(vm.Games).Entry.Id;
        lib.CreateFile(@"Alpha\Alpha.exe");
        await vm.RefreshLibraryAsync();
        Assert.Equal(2,vm.Games.Count);
        Assert.Equal(id,vm.SelectedGame?.Id);
    }

    [Fact]
    public async Task Initialize_opens_saved_library()
    {
        using var lib = new TempLibrary();
        lib.CreateFile(@"GameA\GameA.exe");
        var settings = new FakeSettings { Last = lib.Root };
        var vm = Vm(new FakeRunner(), settings);

        await vm.InitializeAsync();

        Assert.True(vm.IsLibraryOpen);
        Assert.Single(vm.Games);
    }

    [Fact]
    public async Task Initialize_ignores_missing_saved_library()
    {
        var settings = new FakeSettings
        {
            Last = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"))
        };
        var vm = Vm(new FakeRunner(), settings);

        await vm.InitializeAsync();

        Assert.False(vm.IsLibraryOpen);
        Assert.Equal("Choose a library folder", vm.Status);
    }

    [Fact]
    public async Task OpenLibrary_saves_last_library()
    {
        using var lib = new TempLibrary();
        lib.CreateFile(@"GameA\GameA.exe");
        var settings = new FakeSettings();
        var vm = Vm(new FakeRunner(), settings);

        await vm.OpenLibraryAsync(lib.Root);

        Assert.Equal(new[] { lib.Root }, settings.Saved);
    }

    [Fact]
    public async Task OpenLibrary_builds_rows_and_semua_favorit_sidebar()
    {
        using var lib = new TempLibrary();
        lib.CreateFile(@"Zeta\Zeta.exe");
        lib.CreateFile(@"Alpha\Alpha.exe", new string('x', 2048));
        var vm = Vm(new FakeRunner());

        await vm.OpenLibraryAsync(lib.Root);

        Assert.Equal(new[] { "Alpha", "Zeta" }, vm.Games.Select(g => g.Title));
        Assert.Equal(new[] { "All", "Favorites", "Wishlist", "Archives" }, vm.Sidebar.Select(s => s.Label));
        Assert.StartsWith("2 ", vm.Status);
        Assert.True(vm.IsLibraryOpen);
        Assert.Null(vm.EmptyMessage);
        Assert.Equal("Alpha", vm.SelectedRow?.Title);
    }

    [Fact]
    public async Task Favorites_filter_shows_only_favorited_rows()
    {
        using var lib = new TempLibrary();
        lib.CreateFile(@"Alpha\Alpha.exe");
        lib.CreateFile(@"Beta\Beta.exe");
        var vm = Vm(new FakeRunner());
        await vm.OpenLibraryAsync(lib.Root);

        vm.SelectedRow = vm.Games.Single(g => g.Title == "Beta");
        await vm.ToggleFavoriteAsync();
        vm.ShowFavoritesCommand.Execute(null);

        Assert.Equal(new[] { "Beta" }, vm.Games.Select(g => g.Title));
        Assert.True(vm.ShowFavoritesOnly);

        vm.ShowAllCommand.Execute(null);
        Assert.Equal(2, vm.Games.Count);
        Assert.False(vm.ShowFavoritesOnly);
    }

    [Fact]
    public async Task LaunchSelected_requires_selection()
    {
        var runner = new FakeRunner();
        var vm = Vm(runner);

        await vm.LaunchSelectedAsync();

        Assert.Null(runner.Launched);
        Assert.Contains("select", vm.Status, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task LaunchRow_launches_marks_played_and_refreshes()
    {
        using var lib = new TempLibrary();
        lib.CreateFile(@"GameA\GameA.exe");
        var runner = new FakeRunner();
        var vm = Vm(runner);
        await vm.OpenLibraryAsync(lib.Root);

        await vm.LaunchRowAsync(vm.Games[0]);

        Assert.Equal(vm.Games[0].Entry.Id, runner.Launched?.Id);
        Assert.Matches(@"^\d{2}/\d{2}/\d{4}$", vm.Games[0].LastPlayedText);
        Assert.NotNull(vm.Store!.Games[0].LastPlayedUtc);
        Assert.Contains("Launching", vm.Status);
    }

    [Fact]
    public async Task ToggleFavorite_persists_after_reopen()
    {
        using var lib = new TempLibrary();
        lib.CreateFile(@"GameA\GameA.exe");
        var vm = Vm(new FakeRunner());
        await vm.OpenLibraryAsync(lib.Root);

        await vm.ToggleFavoriteAsync();

        Assert.True(vm.Games[0].Entry.Favorite);
        var reopened = await LibraryStore.OpenAsync(lib.Root);
        Assert.True(reopened.Games[0].Favorite);
        Assert.True(vm.IsFavorite);
        Assert.Equal("Remove from favorites", vm.FavoriteAction);
        await vm.ToggleFavoriteAsync();
        Assert.False(vm.IsFavorite);
        Assert.False(vm.Games[0].Entry.Favorite);
        Assert.Equal("Add to favorites", vm.FavoriteAction);
        Assert.False((await LibraryStore.OpenAsync(lib.Root)).Games[0].Favorite);
    }

    [Fact]
    public async Task SetExe_updates_selected_game_and_persists()
    {
        using var lib = new TempLibrary();
        var a = lib.CreateFile(@"GameA\a.exe", "x");
        lib.CreateFile(@"GameA\game.exe", new string('x', 4096));
        var vm = Vm(new FakeRunner());
        await vm.OpenLibraryAsync(lib.Root);
        Assert.Equal("GameA/game.exe", vm.Games[0].Entry.RelativePath);

        await vm.SetExeAsync(a);

        Assert.Equal(a, vm.Games[0].Entry.AbsolutePath);
        var reopened = await LibraryStore.OpenAsync(lib.Root);
        Assert.Equal(a, reopened.Games[0].AbsolutePath);
    }

    [Fact]
    public async Task Screenshot_selection_sets_entry_flag()
    {
        using var lib = new TempLibrary();
        lib.CreateFile(@"GameA\GameA.exe");
        var vm = Vm(new FakeRunner());
        await vm.OpenLibraryAsync(lib.Root);

        var shot = Path.Combine(Path.GetTempPath(), "gl-tests", Guid.NewGuid().ToString("N") + ".png");
        Directory.CreateDirectory(Path.GetDirectoryName(shot)!);
        var original = SampleImage(1920,1080);
        await File.WriteAllBytesAsync(shot, original);

        await vm.SetScreenshotAsync(shot);

        Assert.True(vm.Games[0].Entry.HasScreenshot);
        Assert.Equal(original, await File.ReadAllBytesAsync(shot));
        using var image = SkiaSharp.SKBitmap.Decode(vm.Games[0].Entry.ScreenshotPath);
        Assert.Equal((1280,720),(image.Width,image.Height));
        File.Delete(shot);
    }

    [Fact]
    public async Task Launch_sets_screenshot_target()
    {
        using var lib = new TempLibrary();
        lib.CreateFile("GameA/GameA.exe");
        var vm = Vm(new FakeRunner());
        await vm.OpenLibraryAsync(lib.Root);

        await vm.LaunchRowAsync(vm.Games[0]);

        Assert.Equal(vm.Games[0].Entry.Id, vm.ScreenshotTarget?.Id);
    }

    [Fact]
    public async Task SaveScreenshot_writes_game_folder_and_refreshes_entry()
    {
        using var lib = new TempLibrary();
        lib.CreateFile("GameA/GameA.exe");
        var vm = Vm(new FakeRunner());
        await vm.OpenLibraryAsync(lib.Root);

        var path = await vm.SaveScreenshotAsync(vm.Games[0].Entry, SampleImage(240,320));
        using var image = SkiaSharp.SKBitmap.Decode(path);
        Assert.Equal((240,320),(image.Width,image.Height));
        Assert.Equal("WEBP",System.Text.Encoding.ASCII.GetString(File.ReadAllBytes(path!),8,4));

        Assert.True(File.Exists(Path.Combine(lib.Root, "GameA", "screenshot.webp")));
        Assert.Equal(path, vm.Games[0].Entry.ScreenshotPath);
    }

    [Fact]
    public async Task Empty_library_and_missing_folder_report_clear_states()
    {
        using var lib = new TempLibrary();
        var vm = Vm(new FakeRunner());

        await vm.OpenLibraryAsync(lib.Root);
        Assert.Equal("No games found in this folder.", vm.EmptyMessage);

        await vm.OpenLibraryAsync(Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N")));
        Assert.Equal("Click Set Folder to choose a library.", vm.EmptyMessage);
        Assert.False(vm.IsLibraryOpen);
    }
    private static byte[] SampleImage(int width, int height)
    {
        using var bmp = new SkiaSharp.SKBitmap(width,height);
        bmp.Erase(SkiaSharp.SKColors.SteelBlue);
        using var png = bmp.Encode(SkiaSharp.SKEncodedImageFormat.Png,100);
        return png.ToArray();
    }

    [Fact]
    public void InvalidImageCannotReplaceScreenshot()
    {
        Assert.Throws<InvalidDataException>(() => GameLauncher.App.Services.ScreenshotEncoder.Encode([1,2]));
    }
}
