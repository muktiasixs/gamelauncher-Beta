using GameLauncher.Core.Models;

namespace GameLauncher.Core.Storage;

public enum GameSort
{
    Title,
    LastPlayed,
    Size,
    Added
}

public sealed record GameFilterState(
    string? SearchText = null,
    string? Category = null,
    bool FavoritesOnly = false,
    bool MissingCoverOnly = false,
    GameSort Sort = GameSort.Title);

public static class GameQuery
{
    public const string NoCategory = "";

    public static IReadOnlyList<GameEntry> Apply(IEnumerable<GameEntry> games, GameFilterState filter)
    {
        IEnumerable<GameEntry> query = games;

        var search = filter.SearchText?.Trim();
        if (!string.IsNullOrEmpty(search))
        {
            query = query.Where(g =>
                g.Title.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                (g.Category?.Contains(search, StringComparison.OrdinalIgnoreCase) ?? false));
        }

        if (filter.Category is not null)
        {
            query = filter.Category == NoCategory
                ? query.Where(g => string.IsNullOrWhiteSpace(g.Category))
                : query.Where(g => string.Equals(g.Category, filter.Category, StringComparison.OrdinalIgnoreCase));
        }

        if (filter.FavoritesOnly) query = query.Where(g => g.Favorite);
        if (filter.MissingCoverOnly) query = query.Where(g => !g.HasCover);

        return filter.Sort switch
        {
            GameSort.LastPlayed => query
                .OrderByDescending(g => g.LastPlayedUtc.HasValue)
                .ThenByDescending(g => g.LastPlayedUtc)
                .ThenBy(g => g.Title, StringComparer.OrdinalIgnoreCase)
                .ThenBy(g => g.RelativePath, StringComparer.Ordinal)
                .ToList(),
            GameSort.Size => query
                .OrderByDescending(g => g.SizeBytes.HasValue)
                .ThenByDescending(g => g.SizeBytes)
                .ThenBy(g => g.Title, StringComparer.OrdinalIgnoreCase)
                .ThenBy(g => g.RelativePath, StringComparer.Ordinal)
                .ToList(),
            GameSort.Added => query
                .OrderByDescending(g => g.AddedUtc)
                .ThenBy(g => g.Title, StringComparer.OrdinalIgnoreCase)
                .ThenBy(g => g.RelativePath, StringComparer.Ordinal)
                .ToList(),
            _ => query
                .OrderBy(g => g.Title, StringComparer.OrdinalIgnoreCase)
                .ThenBy(g => g.RelativePath, StringComparer.Ordinal)
                .ToList()
        };
    }
}
