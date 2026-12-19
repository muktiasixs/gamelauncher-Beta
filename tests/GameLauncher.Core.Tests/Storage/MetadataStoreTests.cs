using GameLauncher.Core.Models;
using GameLauncher.Core.Storage;

namespace GameLauncher.Core.Tests.Storage;

public sealed class MetadataStoreTests
{
    [Fact]
    public async Task Save_then_LoadAll_roundtrips_all_fields()
    {
        using var lib = new TempLibrary();
        var store = new MetadataStore(lib.Root);
        var metadata = new GameMetadata
        {
            Id = Guid.NewGuid().ToString("D"),
            RelativePath = "GameA/GameA.exe",
            Title = "Game A",
            Category = "Horror",
            CoverVersion = 2,
            Favorite = true,
            AddedUtc = new DateTimeOffset(2026, 1, 2, 3, 4, 5, TimeSpan.Zero),
            LastPlayedUtc = new DateTimeOffset(2026, 2, 3, 4, 5, 6, TimeSpan.Zero)
        };

        await store.SaveAsync(metadata);
        var loaded = await store.LoadAllAsync();

        var only = Assert.Single(loaded);
        Assert.Equal(metadata, only);
        Assert.True(File.Exists(Path.Combine(lib.Root, metadata.Id + ".json")));
    }

    [Fact]
    public async Task LoadAll_ignores_corrupt_files()
    {
        using var lib = new TempLibrary();
        var store = new MetadataStore(lib.Root);
        await store.SaveAsync(new GameMetadata
        {
            Id = "good",
            RelativePath = "A/A.exe",
            Title = "A",
            AddedUtc = DateTimeOffset.UnixEpoch
        });
        await File.WriteAllTextAsync(Path.Combine(lib.Root, "broken.json"), "{not json");

        var loaded = await store.LoadAllAsync();

        Assert.Single(loaded);
        Assert.Equal("good", loaded[0].Id);
    }

    [Fact]
    public async Task Save_overwrites_existing_file()
    {
        using var lib = new TempLibrary();
        var store = new MetadataStore(lib.Root);
        var metadata = new GameMetadata
        {
            Id = "id-1",
            RelativePath = "A/A.exe",
            Title = "Old",
            AddedUtc = DateTimeOffset.UnixEpoch
        };
        await store.SaveAsync(metadata);

        metadata.Title = "New";
        await store.SaveAsync(metadata);
        var loaded = await store.LoadAllAsync();

        Assert.Equal("New", Assert.Single(loaded).Title);
    }
}
