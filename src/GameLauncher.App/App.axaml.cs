using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using GameLauncher.App.Services;
using GameLauncher.App.ViewModels;
using GameLauncher.Core.Storage;
using GameLauncher.Platform.Windows;

namespace GameLauncher.App;

public partial class App : Application
{
    public override void Initialize() => AvaloniaXamlLoader.Load(this);

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            desktop.ShutdownMode = Avalonia.Controls.ShutdownMode.OnMainWindowClose;
            var runner = new WindowsGameRunner();
            var capture = new WindowsWindowCapture();
            var vm = new MainWindowViewModel(
                runner,
                new WindowsGameShell(),
                new BitmapImageLoader(),
                new AppSettingsStore(),
                new WindowsIconExtractor());

            var window = new MainWindow { DataContext = vm };
            var toast = new ScreenshotToastWindow();
            var hotkey = new WindowsGlobalHotkey();
            var coordinator = new ScreenshotCoordinator(
                hotkey,
                capture,
                new WindowsClipboardImages(),
                new WindowsSnippingTool(),
                () => vm.ScreenshotTarget,
                (game, bytes) => vm.SaveScreenshotAsync(game, bytes),
                vm.SetStatus,
                toast.ShowMessage);

            vm.AttachScreenshotCoordinator(coordinator);
            var reminder = new CaptureReminder(vm, coordinator, capture);
            window.Recall.Click += (_, _) => reminder.Reopen();
            runner.Started += reminder.Start;
            desktop.MainWindow = window;

            reminder.Ended += hotkey.Unregister;
            runner.Started += (_,_) => {
                var active = new[] { vm.CaptureHotkey, "Ctrl+Shift+F10", "Ctrl+Alt+F9" }
                    .FirstOrDefault(key => coordinator.TryStart(key, out _));
                vm.ShortcutHint = active == null ? "Shortcut unavailable • Use the capture button" : active + "  •  Screenshot";
                reminder.Hint.Text = active == null ? "No screenshot yet" : "No screenshot yet  •  " + active;
            };
            desktop.Exit += (_, _) => coordinator.Dispose();
        }

        base.OnFrameworkInitializationCompleted();
    }
}
