using GameLauncher.Core.Storage;

namespace GameLauncher.Core.Tests.Storage;

public sealed class LauncherPathsTests
{
    [Fact]
    public void Resolve_uses_library_folder_when_writable()
    {
        using var lib = new TempLibrary();

        var paths = LauncherPaths.Resolve(lib.Root, _ => true);

        Assert.False(paths.IsFallback);
        Assert.Equal(Path.Combine(lib.Root, "mygamelauncher"), paths.DataDirectory);
        Assert.Equal(Path.Combine(paths.DataDirectory, "meta"), paths.MetaDirectory);
        Assert.Equal(Path.Combine(paths.DataDirectory, "covers"), paths.CoversDirectory);
        Assert.Equal(Path.Combine(paths.DataDirectory, "thumbs"), paths.ThumbsDirectory);
        Assert.Equal(Path.Combine(paths.DataDirectory, "index.json"), paths.IndexPath);
        Assert.Equal(Path.Combine(paths.DataDirectory, "config.json"), paths.ConfigPath);
    }

    [Fact]
    public void Resolve_falls_back_to_local_app_data_when_not_writable()
    {
        using var lib = new TempLibrary();

        var paths = LauncherPaths.Resolve(lib.Root, _ => false);
        var local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);

        Assert.True(paths.IsFallback);
        Assert.StartsWith(Path.Combine(local, "GameLauncher", "libraries"), paths.DataDirectory);
        Assert.Equal(12, Path.GetFileName(paths.DataDirectory).Length);
        Assert.NotEqual(Path.Combine(lib.Root, "mygamelauncher"), paths.DataDirectory);
    }

    [Fact]
    public void Resolve_fallback_is_stable_and_distinct_per_library()
    {
        using var a = new TempLibrary();
        using var b = new TempLibrary();

        var first = LauncherPaths.Resolve(a.Root, _ => false);
        var second = LauncherPaths.Resolve(a.Root, _ => false);
        var other = LauncherPaths.Resolve(b.Root, _ => false);

        Assert.Equal(first.DataDirectory, second.DataDirectory);
        Assert.NotEqual(first.DataDirectory, other.DataDirectory);
    }

    [Fact]
    public void Resolve_fallback_ignores_trailing_separator()
    {
        using var lib = new TempLibrary();

        var plain = LauncherPaths.Resolve(lib.Root, _ => false);
        var trailing = LauncherPaths.Resolve(lib.Root + Path.DirectorySeparatorChar, _ => false);

        Assert.Equal(plain.DataDirectory, trailing.DataDirectory);
        Assert.Equal(plain.LibraryRoot, trailing.LibraryRoot);
    }
}
