using System.Text.Json;
using GameLauncher.Core.Models;

namespace GameLauncher.Core.Storage;

public sealed class MetadataStore
{
    private static readonly JsonSerializerOptions Options = new() { WriteIndented = true };
    private readonly string _directory;

    public MetadataStore(string metaDirectory)
    {
        _directory = metaDirectory;
        Directory.CreateDirectory(_directory);
    }

    public async Task<IReadOnlyList<GameMetadata>> LoadAllAsync(CancellationToken ct = default)
    {
        var results = new List<GameMetadata>();
        foreach (var file in Directory.EnumerateFiles(_directory, "*.json"))
        {
            ct.ThrowIfCancellationRequested();
            try
            {
                await using var stream = File.OpenRead(file);
                var metadata = await JsonSerializer.DeserializeAsync<GameMetadata>(stream, Options, ct);
                if (metadata is not null && !string.IsNullOrWhiteSpace(metadata.Id))
                    results.Add(metadata);
            }
            catch (JsonException)
            {
            }
        }

        return results;
    }

    public async Task SaveAsync(GameMetadata metadata, CancellationToken ct = default)
    {
        Directory.CreateDirectory(_directory);
        var path = Path.Combine(_directory, metadata.Id + ".json");
        var temp = path + ".tmp";
        await using (var stream = File.Create(temp))
            await JsonSerializer.SerializeAsync(stream, metadata, Options, ct);
        File.Move(temp, path, overwrite: true);
    }
}
