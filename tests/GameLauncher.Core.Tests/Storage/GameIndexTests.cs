using GameLauncher.Core.Storage;

namespace GameLauncher.Core.Tests.Storage;

public sealed class GameIndexTests
{
    [Fact]
    public async Task Load_returns_empty_index_when_file_is_missing()
    {
        using var lib = new TempLibrary();

        var index = await GameIndex.LoadAsync(Path.Combine(lib.Root, "index.json"));

        Assert.Empty(index.Entries);
        Assert.Null(index.FindId("GameA/GameA.exe"));
    }

    [Fact]
    public void Set_and_FindId_are_case_insensitive_and_separator_insensitive()
    {
        var index = new GameIndex();

        index.Set(@"GameA\GameA.exe", "id-1");

        Assert.Equal("id-1", index.FindId("GameA/GameA.exe"));
        Assert.Equal("id-1", index.FindId("gamea/gamea.exe"));
        Assert.Null(index.FindId("GameB/GameB.exe"));
    }

    [Fact]
    public async Task Set_survives_save_and_reload_and_remove_deletes()
    {
        using var lib = new TempLibrary();
        var path = Path.Combine(lib.Root, "index.json");
        var index = new GameIndex();
        index.Set("GameA/GameA.exe", "id-1");
        index.Set("GameB/GameB.exe", "id-2");

        await index.SaveAsync(path);
        var reloaded = await GameIndex.LoadAsync(path);
        reloaded.Remove("GameA/GameA.exe");
        await reloaded.SaveAsync(path);
        var final = await GameIndex.LoadAsync(path);

        Assert.Equal("id-2", final.FindId("GameB/GameB.exe"));
        Assert.Null(final.FindId("GameA/GameA.exe"));
        Assert.Contains("\"Version\": 1", await File.ReadAllTextAsync(path));
    }

    [Fact]
    public void Set_overwrites_existing_key()
    {
        var index = new GameIndex();
        index.Set("GameA/GameA.exe", "old");
        index.Set("gamea/gamea.exe", "new");

        Assert.Equal("new", index.FindId("GameA/GameA.exe"));
        Assert.Single(index.Entries);
    }
}
