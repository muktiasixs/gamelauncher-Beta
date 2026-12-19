using System.Collections.ObjectModel;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GameLauncher.App.Services;
using GameLauncher.Core.Capture;
using GameLauncher.Core.Models;
using GameLauncher.Core.Platform;
using GameLauncher.Core.Storage;

namespace GameLauncher.App.ViewModels;

public sealed record SidebarItem(string Label, bool FavoritesOnly);

public partial class MainWindowViewModel : ObservableObject
{
    private readonly IGameRunner _runner;
    private readonly IGameShell _shell;
    private readonly IImageLoader _images;
    private readonly IAppSettings _settings;
    private readonly IIconExtractor _icons;
    private string? _lastLaunchedId;

    [ObservableProperty]
    private string _status = "Choose a library folder";

    [ObservableProperty]
    private SidebarItem? _selectedSidebar;

    [ObservableProperty]
    private GameRowViewModel? _selectedRow;

    [ObservableProperty]
    private Bitmap? _selectedIcon;

    [ObservableProperty]
    private Bitmap? _selectedScreenshot;

    [ObservableProperty]
    private IBrush? _selectedPlaceholderBrush;

    [ObservableProperty]
    private string? _emptyMessage;

    [ObservableProperty]
    private bool _isLibraryOpen;

    [ObservableProperty]
    private string _libraryPath = "";

    public ObservableCollection<GameRowViewModel> Games { get; } = new();
    public ObservableCollection<SidebarItem> Sidebar { get; } = new()
    {
        new("All", false),
        new("Favorites", true), new("Wishlist", false), new("Archives", false)
    };

    public LibraryStore? Store { get; private set; }
    public ScreenshotCoordinator? ScreenshotCoordinator { get; private set; }
    public bool IsFavorite => SelectedGame?.Favorite == true;
    public string FavoriteAction => IsFavorite ? "Remove from favorites" : "Add to favorites";
    public GameEntry? SelectedGame => SelectedRow?.Entry;
    public GameEntry? ScreenshotTarget
    {
        get
        {
            var last = _lastLaunchedId is null
                ? null
                : Store?.Games.FirstOrDefault(game => game.Id == _lastLaunchedId);
            return GameLauncher.Core.Capture.ScreenshotTarget.Resolve(last, SelectedGame);
        }
    }

    public string CaptureHotkey => Store?.Config.CaptureHotkey ?? "Ctrl+Alt+F12";
    public string SelectedInitials => SelectedGame is null
        ? "?"
        : PlaceholderVisuals.Initials(SelectedGame.Title);
    public bool IsArchives => SelectedSidebar?.Label == "Archives";
    public bool IsWishlist => SelectedSidebar?.Label == "Wishlist";
    [ObservableProperty] private string _shortcutHint = "Shortcut available while playing";
    public bool ShowFavoritesOnly => SelectedSidebar?.FavoritesOnly ?? false;
    public string SelectedFolderPath => SelectedGame is null
        ? ""
        : Path.GetDirectoryName(SelectedGame.AbsolutePath) ?? "";
    public string SelectedLastPlayedText => SelectedRow?.LastPlayedText ?? "";
    public bool HasSelectedIcon => SelectedIcon is not null;
    public bool HasSelectedScreenshot => SelectedScreenshot is not null;
    public string SelectedFolderName => SelectedRow?.FolderName ?? "";
    public string SelectedSizeText => SelectedRow?.SizeText ?? "";

    public MainWindowViewModel(
        IGameRunner runner,
        IGameShell shell,
        IImageLoader images,
        IAppSettings settings,
        IIconExtractor icons)
    {
        _runner = runner;
        _shell = shell;
        _images = images;
        _settings = settings;
        _icons = icons;
        SelectedSidebar = Sidebar[0];
    }

    public event Action<LauncherPaths?>? LibraryChanged;

    public async Task InitializeAsync()
    {
        var last = await _settings.LoadLastLibraryAsync();
        if (!string.IsNullOrWhiteSpace(last) && Directory.Exists(last))
            await OpenLibraryAsync(last);
    }

    public async Task RefreshLibraryAsync()
    {
        if (Store is null) { Status = "Choose a library folder"; return; }
        var previous = Store;
        Status = "Refreshing library…";
        try
        {
            var updated = await LibraryStore.OpenAsync(previous.Paths.LibraryRoot, iconExtractor: _icons);
            if (Store != previous) return;
            Store = updated;
            RefreshRows();
            Status = $"Library refreshed · {Store.Games.Count} games";
        }
        catch (Exception ex) { Status = $"Refresh failed: {ex.Message}"; }
    }

    public async Task OpenLibraryAsync(string path)
    {
        try
        {
            Store = await LibraryStore.OpenAsync(path, iconExtractor: _icons);
            IsLibraryOpen = true;
            LibraryPath = Store.Paths.LibraryRoot;

            RefreshRows();
            Status = $"{Games.Count} games in library";
            try
            {
                if (_settings is AppSettingsStore local) await local.ImportLegacyAsync(Store.Paths);
                await _settings.SaveLastLibraryAsync(Store.Paths.LibraryRoot);
            }
            catch (Exception ex) { Status = $"Could not update last library: {ex.Message}"; }
            LibraryChanged?.Invoke(Store.Paths);
            if (Store.Paths.IsFallback) Status = $"Read-only library. Settings stored in {Store.Paths.DataDirectory}";
        }
        catch (Exception ex)
        {
            Reset();
            LibraryChanged?.Invoke(null);
            EmptyMessage = "Click Set Folder to choose a library.";
            Status = $"Could not open library: {ex.Message}";
        }
    }

    [RelayCommand]
    public async Task LaunchSelectedAsync()
    {
        if (Store is null || SelectedGame is null)
        {
            Status = "Select a game first";
            return;
        }

        await LaunchAsync(SelectedGame);
    }

    [RelayCommand]
    public async Task LaunchRowAsync(GameRowViewModel? row)
    {
        if (row is null) return;
        await LaunchAsync(row.Entry);
    }

    private async Task LaunchAsync(GameEntry game)
    {
        if (Store is null)
        {
            Status = "Select a game first";
            return;
        }

        try
        {
            await _runner.LaunchAsync(game);
            _lastLaunchedId = game.Id;
            await Store.MarkPlayedAsync(game.Id);
            RefreshRows(game.Id);
            Status = $"Launching {game.Title}";
        }
        catch (Exception ex)
        {
            Status = $"Could not launch {game.Title}: {ex.Message}";
        }
    }

    [RelayCommand]
    public async Task ToggleFavoriteAsync()
    {
        if (Store is null || SelectedGame is null)
        {
            Status = "Select a game first";
            return;
        }

        var game = SelectedGame;
        var makeFavorite = !game.Favorite;
        await Store.SetFavoriteAsync(game.Id, makeFavorite);
        RefreshRows(game.Id);
        Status = makeFavorite ? $"Added to favorites: {game.Title}" : $"Removed from favorites: {game.Title}";
    }

    public async Task SetExeAsync(string absolutePath)
    {
        if (Store is null || SelectedGame is null)
        {
            Status = "Select a game first";
            return;
        }

        var id = SelectedGame.Id;
        try
        {
            await Store.SetExeAsync(id, absolutePath);
            var root = Store.Paths.LibraryRoot;
            await OpenLibraryAsync(root);
            RefreshRows(id);
            Status = SelectedGame is null ? "Executable updated" : $"Executable updated: {SelectedGame.Title}";
        }
        catch (Exception ex)
        {
            Status = $"Could not change executable: {ex.Message}";
        }
    }

    public void AttachScreenshotCoordinator(ScreenshotCoordinator coordinator) =>
        ScreenshotCoordinator = coordinator;

    public void SetStatus(string status) => Status = status;

    public async Task<string?> SaveScreenshotAsync(
        GameEntry game,
        byte[] bytes,
        CancellationToken ct = default)
    {
        if (Store is null || !Store.Games.Any(g => g.Id == game.Id)) return null;

        var store = Store;
        var webp = await Task.Run(() => ScreenshotEncoder.Encode(bytes), ct);
        if (Store != store) return null;
        await store.SetScreenshotAsync(game.Id, webp, ct);
        if (Store != store) return null;
        RefreshRows(game.Id);
        return Store.Games.FirstOrDefault(item => item.Id == game.Id)?.ScreenshotPath;
    }

    public async Task SetScreenshotAsync(string absolutePath)
    {
        if (Store is null || SelectedGame is null)
        {
            Status = "Select a game first";
            return;
        }

        var id = SelectedGame.Id;
        try
        {
            var store = Store;
            var bytes = await File.ReadAllBytesAsync(absolutePath);
            var webp = await Task.Run(() => ScreenshotEncoder.Encode(bytes));
            if (Store != store) return;
            await store.SetScreenshotAsync(id, webp);
            if (Store != store) return;
            RefreshRows(id);
            Status = SelectedGame is null ? "Screenshot updated" : $"Screenshot updated: {SelectedGame.Title}";
        }
        catch (Exception ex)
        {
            Status = $"Could not update screenshot: {ex.Message}";
        }
    }

    [RelayCommand]
    public void OpenFolder()
    {
        if (SelectedGame is null)
        {
            Status = "Select a game first";
            return;
        }

        _shell.OpenFolder(Path.GetDirectoryName(SelectedGame.AbsolutePath) ?? "");
    }

    [RelayCommand]
    public void ShowAll() => SelectedSidebar = Sidebar[0];

    [RelayCommand]
    public void ShowFavorites() => SelectedSidebar = Sidebar[1];

    partial void OnSelectedSidebarChanged(SidebarItem? value)
    {
        OnPropertyChanged(nameof(IsArchives)); OnPropertyChanged(nameof(ShowFavoritesOnly)); OnPropertyChanged(nameof(IsWishlist));
        RefreshRows();
    }

    partial void OnSelectedRowChanged(GameRowViewModel? value)
    {
        SelectedIcon = value is null ? null : _images.Load(value.Entry.IconPath);
        SelectedScreenshot = value is null ? null : _images.Load(value.Entry.ScreenshotPath);
        SelectedPlaceholderBrush = value?.PlaceholderBrush;
        OnPropertyChanged(nameof(SelectedGame));
        OnPropertyChanged(nameof(IsFavorite));
        OnPropertyChanged(nameof(FavoriteAction));
        OnPropertyChanged(nameof(SelectedInitials));
        OnPropertyChanged(nameof(SelectedFolderPath));
        OnPropertyChanged(nameof(SelectedFolderName));
        OnPropertyChanged(nameof(SelectedSizeText));
        OnPropertyChanged(nameof(SelectedLastPlayedText));
        OnPropertyChanged(nameof(HasSelectedIcon));
        OnPropertyChanged(nameof(HasSelectedScreenshot));
    }

    public string Query { get; private set; } = "";
    public void Filter(string query) { Query = query.Trim(); RefreshRows(); }

    private GameSort order;
    private int filterIndex;
    public void SetView(GameSort sort, int filter)
    {
        order = sort;
        filterIndex = filter;
        RefreshRows();
    }

    private void RefreshRows(string? selectedId = null)
    {
        if (Store is null)
        {
            Games.Clear();
            EmptyMessage = "Click Set Folder to choose a library.";
            return;
        }

        var id = selectedId ?? SelectedRow?.Entry.Id;
        var matches = Store.Games
            .Where(game => game.Title.Contains(Query, StringComparison.OrdinalIgnoreCase)
                || game.RelativePath.Contains(Query, StringComparison.OrdinalIgnoreCase))
            .Where(game => filterIndex switch {
                1 => game.LastPlayedUtc == null,
                2 => !game.HasScreenshot,
                3 => game.SizeBytes >= 1_000_000_000,
                _ => true
            });
        var rows = GameQuery.Apply(matches, new GameFilterState(FavoritesOnly: ShowFavoritesOnly, Sort: order));

        Games.Clear();
        foreach (var game in rows)
            Games.Add(new GameRowViewModel(game, _images.Load(game.IconPath)));

        SelectedRow = Games.FirstOrDefault(r => r.Entry.Id == id) ?? Games.FirstOrDefault();
        UpdateEmptyMessage();
    }

    private void UpdateEmptyMessage()
    {
        if (Store is null)
            EmptyMessage = "Click Set Folder to choose a library.";
        else if (Games.Count > 0)
            EmptyMessage = null;
        else if (Store.Games.Count == 0)
            EmptyMessage = "No games found in this folder.";
        else if (ShowFavoritesOnly)
            EmptyMessage = "No favorites yet.";
        else
            EmptyMessage = "No matching games.";
    }

    private void Reset()
    {
        Store = null;
        IsLibraryOpen = false;
        LibraryPath = "";
        Games.Clear();
        SelectedRow = null;
        SelectedIcon = null;
        SelectedScreenshot = null;
        SelectedPlaceholderBrush = null;
    }
}
