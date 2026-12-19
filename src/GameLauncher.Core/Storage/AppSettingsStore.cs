using System.Text.Json;

namespace GameLauncher.Core.Storage;

public interface IAppSettings
{
    Task<string?> LoadLastLibraryAsync(CancellationToken ct = default);
    Task SaveLastLibraryAsync(string libraryRoot, CancellationToken ct = default);
}

public sealed class AppSettingsStore : IAppSettings
{
    private readonly string _settingsPath;

    public AppSettingsStore(string? settingsPath = null) =>
        _settingsPath = settingsPath ?? Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "GameLauncher",
            "app.json");

    public async Task<string?> LoadLastLibraryAsync(CancellationToken ct = default)
    {
        try
        {
            if (!File.Exists(_settingsPath)) return null;

            await using var stream = File.OpenRead(_settingsPath);
            using var document = await JsonDocument.ParseAsync(stream, cancellationToken: ct);
            if (!document.RootElement.TryGetProperty("LastLibraryPath", out var value) ||
                value.ValueKind != JsonValueKind.String)
                return null;

            var path = value.GetString();
            return string.IsNullOrWhiteSpace(path) ? null : path;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException or InvalidOperationException)
        {
            return null;
        }
    }

    public async Task ImportLegacyAsync(LauncherPaths paths)
    {
        if (!File.Exists(_settingsPath)) return;
        using var doc = JsonDocument.Parse(await File.ReadAllTextAsync(_settingsPath));
        if (doc.RootElement.TryGetProperty("LibraryScoped", out _) ||
            !doc.RootElement.TryGetProperty("LastLibraryPath", out var last) ||
            !string.Equals(last.GetString(), paths.LibraryRoot, StringComparison.OrdinalIgnoreCase)) return;

        foreach (var name in new[] { "appearance.json", "wishlist.json", "ignored.txt" })
        {
            var source = Path.Combine(Path.GetDirectoryName(_settingsPath)!, name);
            var destination = Path.Combine(paths.DataDirectory, name);
            if (!File.Exists(source) || File.Exists(destination)) continue;
            var temp = destination + "." + Guid.NewGuid().ToString("N") + ".tmp";
            if (name == "appearance.json")
            {
                var settings = System.Text.Json.Nodes.JsonNode.Parse(await File.ReadAllTextAsync(source));
                var image = settings?["Image"]?.GetValue<string>();
                if (!string.IsNullOrEmpty(image) && Path.IsPathFullyQualified(image) && File.Exists(image)
                    && Path.GetExtension(image).ToLowerInvariant() is ".jpg" or ".png" or ".bmp" or ".jpeg")
                {
                    var file = "background-" + Guid.NewGuid().ToString("N") + Path.GetExtension(image);
                    File.Copy(image, Path.Combine(paths.DataDirectory, file));
                    settings!["Image"] = file;
                    await File.WriteAllTextAsync(temp, settings.ToJsonString());
                }
                else File.Copy(source, temp);
            }
            else File.Copy(source, temp);
            File.Move(temp, destination);
        }
    }

    public async Task SaveLastLibraryAsync(string libraryRoot, CancellationToken ct = default)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(_settingsPath)!);

        var temp = _settingsPath + ".tmp";
        var document = new SettingsDocument { LastLibraryPath = libraryRoot };
        await using (var stream = File.Create(temp))
            await JsonSerializer.SerializeAsync(stream, document, cancellationToken: ct);

        File.Move(temp, _settingsPath, overwrite: true);
    }

    private sealed class SettingsDocument
    {
        public bool LibraryScoped { get; set; } = true;
        public string? LastLibraryPath { get; set; }
    }
}
