using System.Text.Json;

namespace GameLauncher.Core.Storage;

public sealed class GameIndex
{
    private static readonly JsonSerializerOptions Options = new() { WriteIndented = true };
    private readonly Dictionary<string, string> _entries = new(StringComparer.OrdinalIgnoreCase);

    public IReadOnlyDictionary<string, string> Entries => _entries;

    public static async Task<GameIndex> LoadAsync(string indexPath, CancellationToken ct = default)
    {
        var index = new GameIndex();
        if (!File.Exists(indexPath)) return index;

        await using var stream = File.OpenRead(indexPath);
        using var document = await JsonDocument.ParseAsync(stream, cancellationToken: ct);
        if (!document.RootElement.TryGetProperty("Entries", out var entries) ||
            entries.ValueKind != JsonValueKind.Object)
            return index;

        foreach (var property in entries.EnumerateObject())
        {
            if (string.IsNullOrWhiteSpace(property.Name) ||
                property.Value.ValueKind != JsonValueKind.String ||
                !IsSafeId(property.Value.GetString()))
                continue;
            index.Set(property.Name, property.Value.GetString()!);
        }

        return index;
    }

    public string? FindId(string relativePath) =>
        _entries.TryGetValue(NormalizeKey(relativePath), out var id) ? id : null;

    public void Set(string relativePath, string id) => _entries[NormalizeKey(relativePath)] = id;

    public void Remove(string relativePath) => _entries.Remove(NormalizeKey(relativePath));

    public async Task SaveAsync(string indexPath, CancellationToken ct = default)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(indexPath)!);
        var document = new IndexDocument { Entries = new Dictionary<string, string>(_entries) };
        var temp = indexPath + ".tmp";
        await using (var stream = File.Create(temp))
            await JsonSerializer.SerializeAsync(stream, document, Options, ct);
        File.Move(temp, indexPath, overwrite: true);
    }

    public static string NormalizeKey(string relativePath) =>
        relativePath.Trim().Replace('\\', '/').TrimEnd('/');

    private static bool IsSafeId(string? id) =>
        !string.IsNullOrWhiteSpace(id) &&
        id != "." &&
        id != ".." &&
        id.IndexOfAny(Path.GetInvalidFileNameChars()) < 0;

    private sealed class IndexDocument
    {
        public int Version { get; set; } = 1;
        public Dictionary<string, string> Entries { get; set; } = new();
    }
}
