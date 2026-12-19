using GameLauncher.Core.Storage;

namespace GameLauncher.Core.Tests.Storage;

public sealed class AppSettingsStoreTests
{
    [Fact]
    public async Task Legacy_settings_follow_only_the_previous_library_and_do_not_replace_existing_files()
    {
        using var profile = new TempLibrary();
        using var first = new TempLibrary();
        using var second = new TempLibrary();
        var a = LauncherPaths.Resolve(first.Root);
        var b = LauncherPaths.Resolve(second.Root);
        var path = Path.Combine(profile.Root,"app.json");
        var store = new AppSettingsStore(path);
        var wallpaper = Path.Combine(profile.Root,"old.jpg");
        File.WriteAllText(wallpaper,"test");
        File.WriteAllText(path, System.Text.Json.JsonSerializer.Serialize(new { LastLibraryPath=first.Root }));
        File.WriteAllText(Path.Combine(profile.Root,"appearance.json"), System.Text.Json.JsonSerializer.Serialize(new { Image=wallpaper,Dim=20 }));
        File.WriteAllText(Path.Combine(profile.Root,"wishlist.json"),"[]");
        File.WriteAllText(Path.Combine(profile.Root,"ignored.txt"),"old");
        File.WriteAllText(Path.Combine(a.DataDirectory,"ignored.txt"),"keep");
        await store.ImportLegacyAsync(b);
        Assert.False(File.Exists(Path.Combine(b.DataDirectory,"wishlist.json")));
        await store.ImportLegacyAsync(a);
        Assert.Equal("keep", File.ReadAllText(Path.Combine(a.DataDirectory,"ignored.txt")));
        Assert.Equal("[]",File.ReadAllText(Path.Combine(a.DataDirectory,"wishlist.json")));
        var image=System.Text.Json.Nodes.JsonNode.Parse(File.ReadAllText(Path.Combine(a.DataDirectory,"appearance.json")))!["Image"]!.GetValue<string>();
        Assert.Equal(Path.GetFileName(image),image);
        Assert.Equal("test", File.ReadAllText(Path.Combine(a.DataDirectory,image)));
        await store.SaveLastLibraryAsync(second.Root);
        await store.ImportLegacyAsync(b);
        Assert.False(File.Exists(Path.Combine(b.DataDirectory,"wishlist.json")));
    }

    [Fact]
    public async Task Save_and_load_round_trips_last_library()
    {
        using var lib = new TempLibrary();
        var store = new AppSettingsStore(Path.Combine(lib.Root, "app.json"));

        await store.SaveLastLibraryAsync(@"C:\game\lib");

        Assert.Equal(@"C:\game\lib", await store.LoadLastLibraryAsync());
    }

    [Fact]
    public async Task Missing_or_corrupt_file_returns_null()
    {
        using var lib = new TempLibrary();
        var path = Path.Combine(lib.Root, "app.json");
        var store = new AppSettingsStore(path);

        Assert.Null(await store.LoadLastLibraryAsync());

        await File.WriteAllTextAsync(path, "{ not json");
        Assert.Null(await store.LoadLastLibraryAsync());
    }
}
