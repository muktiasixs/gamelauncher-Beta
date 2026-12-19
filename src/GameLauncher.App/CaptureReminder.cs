using Avalonia;
using Avalonia.Controls;
using Avalonia.Threading;
using Avalonia.Media;
using GameLauncher.App.Services;
using GameLauncher.App.ViewModels;
using GameLauncher.Core.Models;
using GameLauncher.Platform.Windows;
using System.Diagnostics;

namespace GameLauncher.App;

internal sealed class CaptureReminder
{
    public event Action? Ended;
    public TextBlock Hint { get; } = new();
    private readonly MainWindowViewModel vm;
    private readonly DispatcherTimer timer = new() { Interval = TimeSpan.FromMilliseconds(700) };
    private readonly Window panel = new() {
        Width=352, SizeToContent=SizeToContent.Height, ShowActivated=false, ShowInTaskbar=false, Topmost=true,
        CanResize=false, SystemDecorations=SystemDecorations.None, Background=Brushes.Transparent,
        TransparencyLevelHint=[WindowTransparencyLevel.Transparent]
    };
    private readonly TextBlock title = new() { TextTrimming=TextTrimming.CharacterEllipsis };
    private Process? process;
    private string id="";
    private bool dismissed, busy, manual;
    private readonly Button take = new() { Content="Screenshot Now", Classes={"primary"}, FontWeight=FontWeight.SemiBold };
    private readonly Button skip = new() { Content="Don't ask again", Background=Brush.Parse("#2B2B2B"), BorderBrush=Brush.Parse("#414141") };
    private string ignored = "";
    public CaptureReminder(MainWindowViewModel model, ScreenshotCoordinator coordinator, WindowsWindowCapture capture)
    {
        vm=model;
        var close = new Button {
            Content="\uE8BB", FontFamily=new FontFamily("Segoe MDL2 Assets"), FontSize=10,
            Width=26, Height=26, MinHeight=26, Padding=new Thickness(0), CornerRadius=new CornerRadius(4),
            Background=Brushes.Transparent, BorderThickness=new Thickness(0)
        };
        ToolTip.SetTip(close, "Dismiss for this session");
        title.FontSize=14;
        title.FontWeight=FontWeight.SemiBold;
        title.VerticalAlignment=Avalonia.Layout.VerticalAlignment.Center;
        Hint.FontSize=12;
        Hint.Foreground=Brush.Parse("#C3C3C3");
        var header = new Grid { ColumnDefinitions=new ColumnDefinitions("*,Auto"), ColumnSpacing=8 };
        Grid.SetColumn(close,1);
        header.Children.Add(title);
        header.Children.Add(close);
        var actions = new Grid { ColumnDefinitions=new ColumnDefinitions("*,*"), ColumnSpacing=8, Margin=new Thickness(0,10,0,0) };
        Grid.SetColumn(skip,1);
        foreach (var button in new[]{take,skip}) {
            button.HorizontalAlignment=Avalonia.Layout.HorizontalAlignment.Stretch;
            button.Height=34;
            button.FontSize=12;
            button.CornerRadius=new CornerRadius(4);
            actions.Children.Add(button);
        }
        panel.Content=new Border {
            Background=Brush.Parse("#1D1D1D"), BorderBrush=Brush.Parse("#414141"),
            BorderThickness=new Thickness(1), CornerRadius=new CornerRadius(8), Padding=new Thickness(14,9,14,14),
            Child=new StackPanel { Spacing=3, Children={header,Hint,actions} }
        };
        title.PointerPressed+=(_,e)=>{if(e.GetCurrentPoint(title).Properties.IsLeftButtonPressed)panel.BeginMoveDrag(e);};
        panel.Closing+=(_,e)=>{ if(e.CloseReason==WindowCloseReason.WindowClosing){e.Cancel=true;Dismiss();} };
        take.Click+=async (_,_)=>await coordinator.CaptureAsync();
        coordinator.Saved += savedId => { if (savedId == id) Dismiss(); };
        close.Click+=(_,_)=>Dismiss();
        skip.Click+=(_,_)=>{
            if (manual) { Dismiss(); return; }
            try { Directory.CreateDirectory(Path.GetDirectoryName(ignored)!); File.AppendAllText(ignored,id+Environment.NewLine); }
            catch(Exception ex){vm.SetStatus(ex.Message);}
            Dismiss();
        };
        capture.TargetWindow=Handle;
        coordinator.Capturing+=active=>{busy=active;if(active)panel.Hide();};
        timer.Tick+=(_,_)=>Check();
    }
    private void Dismiss(){manual=false;dismissed=true;panel.Hide();}

    [System.Runtime.InteropServices.DllImport("user32.dll")]
    private static extern bool SetForegroundWindow(IntPtr hwnd);
    [System.Runtime.InteropServices.DllImport("user32.dll")]
    private static extern bool IsIconic(IntPtr hwnd);
    [System.Runtime.InteropServices.DllImport("user32.dll")]
    private static extern bool ShowWindowAsync(IntPtr hwnd, int command);

    public void Reopen()
    {
        if (busy) { vm.SetStatus("Capture in progress"); return; }
        var handle = Handle();
        if (handle == IntPtr.Zero || vm.ScreenshotTarget is not {} target)
        {
            vm.SetStatus("Launch a game and wait for its window to open.");
            return;
        }
        if (vm.SelectedGame?.Id != target.Id)
        {
            vm.SetStatus($"Select the running game: {target.Title}");
            return;
        }
        manual = true;
        dismissed = false;
        take.Content = target.HasScreenshot ? "Replace screenshot" : "Screenshot Now";
        skip.Content = "Cancel";
        Hint.Text = target.HasScreenshot ? "The new capture will replace the current image." : "Capture when you're ready.";
        if (IsIconic(handle)) ShowWindowAsync(handle, 9);
        if (!SetForegroundWindow(handle)) vm.SetStatus("Press Alt+Tab to return to the game.");
        PositionPanel();
        Check();
    }
    private IntPtr Handle(){
        try {
            process?.Refresh();
            return process is { HasExited:false } && vm.ScreenshotTarget?.Id==id ? process.MainWindowHandle : IntPtr.Zero;
        } catch(InvalidOperationException){return IntPtr.Zero;}
    }
    public void Start(GameEntry game,Process started){
        panel.Hide();
        process?.Dispose();
        process=started;
        id=game.Id;
        ignored = Path.Combine(vm.Store!.Paths.DataDirectory, "ignored.txt");
        manual=false;
        take.Content="Screenshot Now";
        skip.Content="Don't ask again";
        dismissed=game.HasScreenshot;
        try { dismissed |= File.Exists(ignored) && File.ReadLines(ignored).Contains(id); } catch(Exception ex){vm.SetStatus(ex.Message);}
        title.Text=game.Title;
        PositionPanel();
        timer.Start();
    }
    private void PositionPanel(){
        if(panel.Screens.Primary is {} screen){
            var area=screen.WorkingArea;
            panel.Position=new PixelPoint(area.Right-(int)((panel.Width+16)*screen.Scaling),area.Y+(int)(16*screen.Scaling));
        }
    }
    private void Check(){
        if(process==null || process.HasExited || vm.ScreenshotTarget?.Id!=id){
            timer.Stop(); Ended?.Invoke(); vm.ShortcutHint="Shortcut available while playing"; Dismiss(); process?.Dispose();process=null;return;
        }
        if(!manual && vm.ScreenshotTarget.HasScreenshot){Dismiss();return;}
        if(!busy && !dismissed && !panel.IsVisible && Handle()!=IntPtr.Zero)panel.Show();
    }
}
