using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using GameLauncher.Core.Platform;

namespace GameLauncher.Platform.Windows;

public sealed class WindowsClipboardImages : IClipboardImages, IDisposable
{
    private const int WmClipboardUpdate = 0x031D;

    private readonly ClipboardWindow _window;
    private readonly object _gate = new();
    private TaskCompletionSource<byte[]?>? _pending;
    private bool _disposed;

    public WindowsClipboardImages()
    {
        _window = new ClipboardWindow();
        _window.ClipboardUpdated += OnClipboardUpdated;
        AddClipboardFormatListener(_window.Handle);
    }

    public async Task<byte[]?> WaitForPngAsync(TimeSpan timeout, CancellationToken ct = default)
    {
        if (_disposed) return null;

        var completion = new TaskCompletionSource<byte[]?>(TaskCreationOptions.RunContinuationsAsynchronously);
        lock (_gate)
        {
            _pending?.TrySetResult(null);
            _pending = completion;
        }

        using var timeoutSource = CancellationTokenSource.CreateLinkedTokenSource(ct);
        timeoutSource.CancelAfter(timeout);
        using var registration = timeoutSource.Token.Register(() => completion.TrySetResult(null));

        try
        {
            return await completion.Task.ConfigureAwait(false);
        }
        finally
        {
            lock (_gate)
            {
                if (ReferenceEquals(_pending, completion))
                    _pending = null;
            }
        }
    }

    public byte[]? TryReadPng()
    {
        try
        {
            if (!Clipboard.ContainsImage()) return null;
            using var image = Clipboard.GetImage();
            if (image is null) return null;

            using var bitmap = new Bitmap(image);
            if (!WindowsImageEncoder.IsAcceptable(bitmap)) return null;
            return WindowsImageEncoder.ToPng(bitmap);
        }
        catch (Exception ex) when (ex is ExternalException or ArgumentException
            or IOException or ThreadStateException)
        {
            return null;
        }
    }

    private void OnClipboardUpdated(object? sender, EventArgs e)
    {
        TaskCompletionSource<byte[]?>? completion;
        lock (_gate)
            completion = _pending;

        if (completion is null) return;

        var png = TryReadPng();
        if (png is not null)
            completion.TrySetResult(png);
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;

        TaskCompletionSource<byte[]?>? completion;
        lock (_gate)
        {
            completion = _pending;
            _pending = null;
        }

        completion?.TrySetResult(null);

        if (_window.Handle != IntPtr.Zero)
            RemoveClipboardFormatListener(_window.Handle);

        _window.ClipboardUpdated -= OnClipboardUpdated;
        _window.DestroyHandle();
    }

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool AddClipboardFormatListener(IntPtr hWnd);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool RemoveClipboardFormatListener(IntPtr hWnd);

    private sealed class ClipboardWindow : NativeWindow
    {
        public event EventHandler? ClipboardUpdated;

        public ClipboardWindow()
        {
            CreateHandle(new CreateParams
            {
                Caption = "GameLauncherClipboard",
                X = -1,
                Y = -1,
                Width = 1,
                Height = 1
            });
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == WmClipboardUpdate)
                ClipboardUpdated?.Invoke(this, EventArgs.Empty);

            base.WndProc(ref m);
        }
    }
}
