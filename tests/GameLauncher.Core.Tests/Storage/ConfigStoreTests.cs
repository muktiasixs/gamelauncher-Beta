using GameLauncher.Core.Models;
using GameLauncher.Core.Storage;

namespace GameLauncher.Core.Tests.Storage;

public sealed class ConfigStoreTests
{
    [Fact]
    public async Task Load_returns_defaults_when_file_is_missing()
    {
        using var lib = new TempLibrary();
        var store = new ConfigStore(lib.Root);

        var result = await store.LoadAsync();

        Assert.Null(result.Config.LastFolderPath);
        Assert.Equal("Dark", result.Config.Theme);
        Assert.Equal("Ctrl+Alt+F12", result.Config.CaptureHotkey);
        Assert.Empty(result.LegacyFavoritePaths);
    }

    [Fact]
    public async Task Load_maps_legacy_BgPath_and_Favorites()
    {
        using var lib = new TempLibrary();
        Directory.CreateDirectory(lib.Root);
        File.WriteAllText(Path.Combine(lib.Root, "config.json"),
            """{"LastFolderPath":"C:\\game","BgPath":"C:\\bg.png","Favorites":["C:\\game\\A\\a.exe"]}""");

        var result = await new ConfigStore(lib.Root).LoadAsync();

        Assert.Equal(@"C:\game", result.Config.LastFolderPath);
        Assert.Equal(@"C:\bg.png", result.Config.BackgroundPath);
        Assert.Equal(new[] { @"C:\game\A\a.exe" }, result.LegacyFavoritePaths);
    }

    [Fact]
    public async Task Save_writes_new_schema_without_legacy_fields_and_roundtrips()
    {
        using var lib = new TempLibrary();
        var store = new ConfigStore(lib.Root);
        var config = new LauncherConfig
        {
            LastFolderPath = @"C:\game",
            BackgroundPath = @"C:\bg.png",
            Theme = "Light",
            CaptureHotkey = "Ctrl+Shift+F12"
        };

        await store.SaveAsync(config);
        var json = await File.ReadAllTextAsync(Path.Combine(lib.Root, "config.json"));
        var reloaded = await store.LoadAsync();

        Assert.Contains("\"BackgroundPath\"", json);
        Assert.DoesNotContain("\"BgPath\"", json);
        Assert.DoesNotContain("\"Favorites\"", json);
        Assert.Equal("Light", reloaded.Config.Theme);
        Assert.Equal("Ctrl+Shift+F12", reloaded.Config.CaptureHotkey);
        Assert.Empty(reloaded.LegacyFavoritePaths);
    }
}
