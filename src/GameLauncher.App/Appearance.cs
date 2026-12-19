using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform.Storage;
using Avalonia.Threading;
using GameLauncher.App.ViewModels;
using System.Text.Json;

namespace GameLauncher.App;

public partial class MainWindow
{
    private readonly DispatcherTimer pause = new() { Interval = TimeSpan.FromMilliseconds(175) };
    private string? prefs;
    private bool loadingAppearance;
    private record Appearance(string Image, double Dim);
    private string paperPath = "";
    private double brightness;
    private void SetupAppearance()
    {
        pause.Tick += (_,_) => {
            pause.Stop();
            if (DataContext is MainWindowViewModel vm && !vm.IsWishlist) vm.Filter(Search.Text ?? "");
            UpdateList();
        };
        PropertyChanged += (_,e) => {
            if (e.Property == WindowStateProperty) ResizeFrame.IsVisible = WindowState == WindowState.Normal;
        };
        ApplyContrast();
        Dimmer.ValueChanged += (_,_) => { ApplyContrast(); SaveAppearance(); };
    }
    private void LoadAppearance(string? directory)
    {
        loadingAppearance = true;
        try {
            prefs = directory == null ? null : Path.Combine(directory, "appearance.json");
            LoadPaper("");
            Dimmer.Value = 40;
            if (prefs == null) return;
            if (!File.Exists(prefs)) { loadingAppearance = false; SaveAppearance(); return; }
            if (JsonSerializer.Deserialize<Appearance>(File.ReadAllText(prefs)) is {} saved) {
                Dimmer.Value = saved.Dim;
                if (!string.IsNullOrEmpty(saved.Image)) {
                    if (Path.GetFileName(saved.Image) != saved.Image) return;
                    var path = Path.Combine(directory!, saved.Image);
                    if (File.Exists(path)) LoadPaper(path);
                    else paperPath = path;
                }
            }
        } catch (Exception) { (DataContext as MainWindowViewModel)?.SetStatus("Could not load background settings"); }
        finally { loadingAppearance = false; }
    }
    private void SaveAppearance()
    {
        if (prefs == null || loadingAppearance) return;
        try {
            var directory = Path.GetDirectoryName(prefs)!;
            var image = string.Equals(Path.GetDirectoryName(paperPath),directory,StringComparison.OrdinalIgnoreCase)
                ? Path.GetFileName(paperPath) : paperPath;
            File.WriteAllText(prefs+".tmp", JsonSerializer.Serialize(new Appearance(image,Dimmer.Value)));
            File.Move(prefs+".tmp",prefs,true);
        } catch (Exception ex) { (DataContext as MainWindowViewModel)?.SetStatus(ex.Message); }
    }
    private void LoadPaper(string path)
    {
        var old = Paper.Source as Bitmap;
        brightness = path == "" ? 0 : GameLauncher.Platform.Windows.PaperTone.Measure(path);
        Paper.Source = path == "" ? null : new Bitmap(path);
        old?.Dispose();
        paperPath = path;
        ApplyContrast();
    }
    private void ApplyContrast()
    {
        var dim = Dimmer.Value / 100;
        var light = brightness * (1-dim) > 130;
        Shade.Background = light ? Brushes.White : Brushes.Black;
        Shade.Opacity = Paper.Source == null ? 0 : light ? .52 : .56 + .44*dim;
        Paper.Opacity = light ? 1-dim : 1;
        GameList.Resources["RowInk"] = light ? Brushes.Black : Brushes.White;
        GameList.Resources["HoverRowBg"] = Brush.Parse(light ? "#DDE6EA" : "#292929");
        GameList.Resources["SelectedRowBg"] = Brush.Parse(light ? "#A6D5FA" : "#10496F");
    }
    private async void PickPaper(object? s,RoutedEventArgs e)
    {
        if (prefs == null) { (DataContext as MainWindowViewModel)?.SetStatus("Choose a library first"); return; }
        var files = await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions {
            Title="Game list background", FileTypeFilter=[new FilePickerFileType("Images"){Patterns=["*.jpg","*.jpeg","*.png","*.bmp"]}] });
        if (files.Count==1) try {
            var source = files[0].Path.LocalPath;
            var path = Path.Combine(Path.GetDirectoryName(prefs)!, "background"+Path.GetExtension(source));
            if (!source.Equals(path,StringComparison.OrdinalIgnoreCase)) {
                var temp = path+".tmp";
                File.Copy(source,temp,true);
                GameLauncher.Platform.Windows.PaperTone.Measure(temp);
                File.Move(temp,path,true);
            }
            LoadPaper(path);
            SaveAppearance();
        }
        catch (Exception) { (DataContext as MainWindowViewModel)?.SetStatus("Could not open image"); }
    }
    private void ClearPaper(object? s,RoutedEventArgs e) { LoadPaper(""); SaveAppearance(); }
    private void SearchChanged(object? s,TextChangedEventArgs e) { pause.Stop(); pause.Start(); }
    private void ResizeEdge(object? sender, PointerPressedEventArgs e)
    {
        if (sender is Border { Tag: string name } && Enum.TryParse<WindowEdge>(name, out var edge)
            && e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
            BeginResizeDrag(edge, e);
    }
    private void DragTitle(object? s,PointerPressedEventArgs e) {
        if (!e.GetCurrentPoint(this).Properties.IsLeftButtonPressed) return;
        if (e.ClickCount==2) Zoom(s,e); else BeginMoveDrag(e);
    }
    private void Minimize(object? s,RoutedEventArgs e) => WindowState=WindowState.Minimized;
    private void Zoom(object? s,RoutedEventArgs e) => WindowState=WindowState==WindowState.Maximized?WindowState.Normal:WindowState.Maximized;
    private void Quit(object? s,RoutedEventArgs e) => Close();
}
