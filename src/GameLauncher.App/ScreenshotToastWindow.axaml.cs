using Avalonia;
using Avalonia.Controls;
using Avalonia.Threading;

namespace GameLauncher.App;

public partial class ScreenshotToastWindow : Window
{
    private readonly DispatcherTimer _timer;

    public ScreenshotToastWindow()
    {
        InitializeComponent();
        _timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(3) };
        _timer.Tick += (_, _) =>
        {
            _timer.Stop();
            Hide();
        };
    }

    public void ShowMessage(string message)
    {
        MessageText.Text = message;
        PositionToast();
        Show();
        _timer.Stop();
        _timer.Start();
    }

    private void PositionToast()
    {
        var screen = Screens.Primary;
        if (screen is null) return;

        const int margin = 16;
        var scale = screen.Scaling;
        var work = screen.WorkingArea;
        var width = (int)Math.Round(Width * scale);
        var height = (int)Math.Round(Height * scale);
        var marginPx = (int)Math.Round(margin * scale);

        Position = new PixelPoint(
            work.X + work.Width - width - marginPx,
            work.Y + work.Height - height - marginPx);
    }

    protected override void OnClosed(EventArgs e)
    {
        _timer.Stop();
        base.OnClosed(e);
    }
}
