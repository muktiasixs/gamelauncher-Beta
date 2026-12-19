using System.Globalization;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using GameLauncher.Core.Models;

namespace GameLauncher.App.ViewModels;

public sealed class GameRowViewModel
{
    public GameRowViewModel(GameEntry entry, Bitmap? icon)
    {
        Entry = entry;
        Icon = icon;
        PlaceholderBrush = new SolidColorBrush(PlaceholderVisuals.ColorFor(entry.Title));
    }

    public GameEntry Entry { get; }
    public Bitmap? Icon { get; }
    public IBrush PlaceholderBrush { get; }
    public string Title => Entry.Title;
    public string Initials => PlaceholderVisuals.Initials(Entry.Title);
    public bool IsMissingIcon => !Entry.HasIcon;
    public string FolderName => BuildFolderName();
    public string SizeText => Entry.SizeBytes is { } size ? FormatSize(size) : "—";
    public string LastPlayedText => Entry.LastPlayedUtc is { } played
        ? played.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture)
        : "Never";

    private string BuildFolderName()
    {
        var directory = Path.GetDirectoryName(Entry.RelativePath.Replace('/', Path.DirectorySeparatorChar));
        return string.IsNullOrEmpty(directory)
            ? Path.GetFileNameWithoutExtension(Entry.RelativePath)
            : directory.Replace('\\', '/');
    }

    private static string FormatSize(long bytes) => bytes switch
    {
        < 1_000 => string.Create(CultureInfo.InvariantCulture, $"{bytes} B"),
        < 1_000_000 => string.Create(CultureInfo.InvariantCulture, $"{bytes / 1000d:0.#} KB"),
        < 1_000_000_000 => string.Create(CultureInfo.InvariantCulture, $"{bytes / 1_000_000d:0.#} MB"),
        _ => string.Create(CultureInfo.InvariantCulture, $"{bytes / 1_000_000_000d:0.##} GB")
    };
}
