using GameLauncher.Core.Models;
using GameLauncher.Core.Storage;

namespace GameLauncher.Core.Tests.Storage;

public sealed class GameQueryTests
{
    private static GameEntry Game(
        string title, string path, string? category = null, bool favorite = false,
        bool hasCover = false, long? size = null,
        DateTimeOffset? lastPlayed = null, DateTimeOffset? added = null) =>
        new(Guid.NewGuid().ToString("D"), @"C:\lib\" + path.Replace('/', '\\'), path, title,
            category, favorite, added ?? DateTimeOffset.UnixEpoch, lastPlayed, size, hasCover);

    private static IReadOnlyList<GameEntry> Sample() => new[]
    {
        Game("Zeta", "Zeta/Zeta.exe", "Horor", favorite: true, hasCover: true, size: 300, lastPlayed: DateTimeOffset.Parse("2026-10-01")),
        Game("alpha", "Alpha/Alpha.exe", "RPG", hasCover: false, size: 100, lastPlayed: DateTimeOffset.Parse("2026-10-20")),
        Game("Beta", "Beta/Beta.exe", null, size: 200, lastPlayed: DateTimeOffset.Parse("2026-10-10"))
    };

    [Fact]
    public void Default_sort_is_title_case_insensitive()
    {
        var result = GameQuery.Apply(Sample(), new GameFilterState());

        Assert.Equal(new[] { "alpha", "Beta", "Zeta" }, result.Select(g => g.Title));
    }

    [Fact]
    public void Search_matches_title_and_category_ignoring_case_and_spaces()
    {
        var byTitle = GameQuery.Apply(Sample(), new GameFilterState(SearchText: "  LP "));
        var byCategory = GameQuery.Apply(Sample(), new GameFilterState(SearchText: "rpg"));

        Assert.Single(byTitle);
        Assert.Equal("alpha", byTitle[0].Title);
        Assert.Single(byCategory);
        Assert.Equal("alpha", byCategory[0].Title);
    }

    [Fact]
    public void Category_filter_distinguishes_all_uncategorized_and_named()
    {
        var all = GameQuery.Apply(Sample(), new GameFilterState());
        var uncategorized = GameQuery.Apply(Sample(), new GameFilterState(Category: GameQuery.NoCategory));
        var named = GameQuery.Apply(Sample(), new GameFilterState(Category: "horor"));

        Assert.Equal(3, all.Count);
        Assert.Single(uncategorized);
        Assert.Equal("Beta", uncategorized[0].Title);
        Assert.Single(named);
        Assert.Equal("Zeta", named[0].Title);
    }

    [Fact]
    public void Favorites_and_missing_cover_filters_combine_with_search()
    {
        var favorites = GameQuery.Apply(Sample(), new GameFilterState(FavoritesOnly: true));
        var missing = GameQuery.Apply(Sample(), new GameFilterState(MissingCoverOnly: true));
        var combined = GameQuery.Apply(Sample(),
            new GameFilterState(SearchText: "a", MissingCoverOnly: true));

        Assert.Single(favorites);
        Assert.Equal("Zeta", favorites[0].Title);
        Assert.Equal(2, missing.Count);
        Assert.DoesNotContain(missing, g => g.HasCover);
        Assert.Equal(2, combined.Count);
    }

    [Fact]
    public void Descending_sorts_put_nulls_last_with_title_tiebreak()
    {
        var byPlayed = GameQuery.Apply(Sample(), new GameFilterState(Sort: GameSort.LastPlayed));
        var bySize = GameQuery.Apply(Sample(), new GameFilterState(Sort: GameSort.Size));

        Assert.Equal(new[] { "alpha", "Beta", "Zeta" }, byPlayed.Select(g => g.Title));
        Assert.Equal(new[] { "Zeta", "Beta", "alpha" }, bySize.Select(g => g.Title));
    }

    [Fact]
    public void Duplicate_titles_stay_distinct_and_stable()
    {
        var games = new[]
        {
            Game("GameA", "B/GameA.exe"),
            Game("GameA", "A/GameA.exe"),
            Game("GameA", "C/GameA.exe")
        };

        var first = GameQuery.Apply(games, new GameFilterState());
        var second = GameQuery.Apply(games.Reverse(), new GameFilterState());

        Assert.Equal(3, first.Count);
        Assert.Equal(first.Select(g => g.RelativePath), second.Select(g => g.RelativePath));
        Assert.Equal(new[] { "A/GameA.exe", "B/GameA.exe", "C/GameA.exe" }, first.Select(g => g.RelativePath));
    }

    [Fact]
    public void Handles_large_libraries_deterministically()
    {
        var games = Enumerable.Range(0, 150)
            .Select(i => Game($"Game {i:D3}", $"G{i:D3}/Game.exe", size: i, hasCover: i % 2 == 0))
            .ToList();

        var filtered = GameQuery.Apply(games, new GameFilterState(MissingCoverOnly: true, Sort: GameSort.Size));
        var again = GameQuery.Apply(games.AsEnumerable().Reverse(), new GameFilterState(MissingCoverOnly: true, Sort: GameSort.Size));

        Assert.Equal(75, filtered.Count);
        Assert.Equal(filtered.Select(g => g.Id), again.Select(g => g.Id));
        Assert.Equal("Game 149", filtered[0].Title);
    }
}
