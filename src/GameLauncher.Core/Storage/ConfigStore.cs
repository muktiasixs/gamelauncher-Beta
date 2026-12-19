using System.Text.Json;
using System.Text.Json.Serialization;
using GameLauncher.Core.Models;

namespace GameLauncher.Core.Storage;

public sealed class ConfigStore
{
    private static readonly JsonSerializerOptions WriteOptions = new()
    {
        WriteIndented = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    private readonly string _configPath;

    public ConfigStore(string dataDirectory)
    {
        _configPath = Path.Combine(dataDirectory, "config.json");
    }

    public async Task<ConfigLoadResult> LoadAsync(CancellationToken ct = default)
    {
        if (!File.Exists(_configPath))
            return new ConfigLoadResult(new LauncherConfig(), Array.Empty<string>());

        await using var stream = File.OpenRead(_configPath);
        using var document = await JsonDocument.ParseAsync(stream, cancellationToken: ct);
        var root = document.RootElement;

        var config = new LauncherConfig
        {
            LastFolderPath = GetString(root, "LastFolderPath"),
            BackgroundPath = GetString(root, "BackgroundPath") ?? GetString(root, "BgPath"),
            Theme = GetString(root, "Theme") ?? "Dark",
            CaptureHotkey = GetString(root, "CaptureHotkey") ?? "Ctrl+Alt+F12"
        };

        var favorites = new List<string>();
        if (root.TryGetProperty("Favorites", out var favoritesElement) &&
            favoritesElement.ValueKind == JsonValueKind.Array)
        {
            foreach (var item in favoritesElement.EnumerateArray())
            {
                if (item.ValueKind == JsonValueKind.String && item.GetString() is { Length: > 0 } value)
                    favorites.Add(value);
            }
        }

        return new ConfigLoadResult(config, favorites);
    }

    public async Task SaveAsync(LauncherConfig config, CancellationToken ct = default)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(_configPath)!);
        var temp = _configPath + ".tmp";
        await using (var stream = File.Create(temp))
            await JsonSerializer.SerializeAsync(stream, config, WriteOptions, ct);
        File.Move(temp, _configPath, overwrite: true);
    }

    private static string? GetString(JsonElement root, string name) =>
        root.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String
            ? value.GetString()
            : null;
}
