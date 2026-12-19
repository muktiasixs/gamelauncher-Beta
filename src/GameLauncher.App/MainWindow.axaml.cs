using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using GameLauncher.App.ViewModels;

namespace GameLauncher.App;

public partial class MainWindow : Window
{
    private bool _initialized;

    public MainWindow() { InitializeComponent(); SetupAppearance();
        SizeChanged += (_,e) => {
            if (WindowState == WindowState.Normal && e.NewSize.Width >= MinWidth)
                normal = normal with { Width=e.NewSize.Width, Height=e.NewSize.Height };
        }; }

    private async void Window_Loaded(object? sender, RoutedEventArgs e)
    {
        if (_initialized) return;
        _initialized = true;

        if (DataContext is MainWindowViewModel vm)
            {
                SetupLibrary(vm);
                vm.LibraryChanged += paths => RestoreLayout(paths?.DataDirectory);
                Closing += (_, _) => SaveLayout();
                await vm.InitializeAsync();
                if (Environment.GetCommandLineArgs().Contains("--wishlist")) vm.SelectedSidebar = vm.Sidebar[2];
                UpdateList();
            }
    }

    private async void ChooseFolder_Click(object? sender, RoutedEventArgs e)
    {
        if (DataContext is not MainWindowViewModel vm) return;

        var folders = await StorageProvider.OpenFolderPickerAsync(new FolderPickerOpenOptions
        {
            AllowMultiple = false,
            Title = "Choose a library folder"
        });

        if (folders.Count == 1)
        {
            SaveLayout();
            try { FolderPicker.IsEnabled = false; await vm.OpenLibraryAsync(folders[0].Path.LocalPath); }
            finally { FolderPicker.IsEnabled = true; }
        }
    }

    private async void ChangeExe_Click(object? sender, RoutedEventArgs e)
    {
        if (DataContext is not MainWindowViewModel vm || vm.SelectedGame is null) return;

        var files = await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            AllowMultiple = false,
            Title = "Choose game executable",
            SuggestedStartLocation = await TryGetFolderAsync(vm.SelectedFolderPath),
            FileTypeFilter = new[]
            {
                new FilePickerFileType("Applications") { Patterns = new[] { "*.exe" } }
            }
        });

        if (files.Count == 1)
            await vm.SetExeAsync(files[0].Path.LocalPath);
    }

    private async void ChooseScreenshot_Click(object? sender, RoutedEventArgs e)
    {
        if (DataContext is not MainWindowViewModel vm || vm.SelectedGame is null) return;

        var files = await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            AllowMultiple = false,
            Title = "Choose screenshot",
            SuggestedStartLocation = await TryGetFolderAsync(vm.SelectedFolderPath),
            FileTypeFilter = new[]
            {
                new FilePickerFileType("Images")
                {
                    Patterns = new[] { "*.png", "*.jpg", "*.jpeg", "*.webp", "*.bmp" }
                }
            }
        });

        if (files.Count == 1)
            await vm.SetScreenshotAsync(files[0].Path.LocalPath);
    }

    private async void Window_KeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key == Key.F5) { e.Handled = true; await RefreshAsync(); return; }
        if (e.Key == Key.F && e.KeyModifiers.HasFlag(KeyModifiers.Control)) { Search.Focus(); Search.SelectAll(); e.Handled = true; return; }
        if (Search.IsFocused) { if (e.Key == Key.Escape) Search.Text = ""; return; }
        if (LinkInput.IsFocused || DataContext is not MainWindowViewModel vm || vm.IsWishlist || vm.IsArchives || vm.ScreenshotCoordinator is null) return;
        if (e.Key != Key.V || !e.KeyModifiers.HasFlag(KeyModifiers.Control)) return;

        e.Handled = true;
        await vm.ScreenshotCoordinator.CaptureClipboardAsync(vm.SelectedGame);
    }

    private async void RefreshClick(object? sender, RoutedEventArgs e) => await RefreshAsync();

    private async Task RefreshAsync()
    {
        if (!FolderPicker.IsEnabled || DataContext is not MainWindowViewModel vm) return;
        try
        {
            FolderPicker.IsEnabled = RefreshLibrary.IsEnabled = false;
            await vm.RefreshLibraryAsync();
            if(vm.IsArchives)ReadArchives();
        }
        finally { FolderPicker.IsEnabled = RefreshLibrary.IsEnabled = true; }
    }

    private sealed record Layout(double Width, double Height, double Details, bool Maximized);
    private string? layoutFile;
    private Layout normal = new(1100,700,320,false);

    private void RestoreLayout(string? directory)
    {
        layoutFile = directory == null ? null : Path.Combine(directory,"layout.json");
        if (!File.Exists(layoutFile)) return;
        try
        {
            var saved = System.Text.Json.JsonSerializer.Deserialize<Layout>(File.ReadAllText(layoutFile));
            if (saved == null) return;
            var screen = Screens.ScreenFromWindow(this) ?? Screens.Primary;
            var maxWidth = screen == null ? 1920 : screen.WorkingArea.Width / screen.Scaling;
            var maxHeight = screen == null ? 1080 : screen.WorkingArea.Height / screen.Scaling;
            WindowState = WindowState.Normal;
            Width = Math.Clamp(saved.Width, MinWidth, Math.Max(MinWidth,maxWidth));
            Height = Math.Clamp(saved.Height, MinHeight, Math.Max(MinHeight,maxHeight));
            if (screen != null) Position = new Avalonia.PixelPoint(
                screen.WorkingArea.X + (int)((maxWidth - Width)*screen.Scaling/2),
                screen.WorkingArea.Y + (int)((maxHeight - Height)*screen.Scaling/2));
            ShellGrid.ColumnDefinitions[0].Width = GridLength.Star;
            ShellGrid.ColumnDefinitions[2].Width = new GridLength(Math.Clamp(saved.Details,260,580));
            normal = saved with { Width=Width, Height=Height };
            if (saved.Maximized) WindowState = WindowState.Maximized;
        }
        catch (Exception ex) { (DataContext as MainWindowViewModel)?.SetStatus(ex.Message); }
    }

    private void SaveLayout()
    {
        if (layoutFile == null || WindowState == WindowState.Minimized) return;
        var details = ShellGrid.ColumnDefinitions[2].ActualWidth;
        var layout = WindowState == WindowState.Maximized
            ? normal with { Details=details, Maximized=true }
            : new Layout(Bounds.Width, Bounds.Height, details, false);
        try
        {
            File.WriteAllText(layoutFile+".tmp",System.Text.Json.JsonSerializer.Serialize(layout));
            File.Move(layoutFile+".tmp",layoutFile,true);
        }
        catch (Exception ex) { (DataContext as MainWindowViewModel)?.SetStatus(ex.Message); }
    }

    private async void GameList_DoubleTapped(object? sender, TappedEventArgs e)
    {
        if (e.GetPosition(GameList).X >= GameList.Bounds.Width - 22) return;
        if (DataContext is MainWindowViewModel vm && vm.SelectedRow is not null)
            await vm.LaunchSelectedAsync();
    }

    private async Task<IStorageFolder?> TryGetFolderAsync(string path)
    {
        if (string.IsNullOrWhiteSpace(path)) return null;

        try { return await StorageProvider.TryGetFolderFromPathAsync(new Uri(path)); }
        catch { return null; }
    }
}
