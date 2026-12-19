using Avalonia;
using Avalonia.Threading;
using GameLauncher.Core.Models;
using GameLauncher.Core.Platform;

namespace GameLauncher.App.Services;

public sealed class ScreenshotCoordinator : IDisposable
{
    private static readonly TimeSpan SnippingTimeout = TimeSpan.FromSeconds(120);

    private readonly IGlobalHotkey _hotkey;
    private readonly IScreenCapture _capture;
    private readonly IClipboardImages _clipboard;
    private readonly ISnippingTool _snipping;
    private readonly Func<GameEntry?> _targetProvider;
    private readonly Func<GameEntry, byte[], Task<string?>> _saveAsync;
    private readonly Action<string> _status;
    private readonly Action<string> _toast;

    public event Action<bool>? Capturing;
    public event Action<string>? Saved;
    private int _capturing;
    private bool _subscribed;
    private bool _disposed;

    public ScreenshotCoordinator(
        IGlobalHotkey hotkey,
        IScreenCapture capture,
        IClipboardImages clipboard,
        ISnippingTool snipping,
        Func<GameEntry?> targetProvider,
        Func<GameEntry, byte[], Task<string?>> saveAsync,
        Action<string> status,
        Action<string> toast)
    {
        _hotkey = hotkey;
        _capture = capture;
        _clipboard = clipboard;
        _snipping = snipping;
        _targetProvider = targetProvider;
        _saveAsync = saveAsync;
        _status = status;
        _toast = toast;
    }

    public bool TryStart(string gesture, out string? error)
    {
        error = null;
        if (_disposed)
        {
            error = "Shortcut unavailable";
            return false;
        }

        if (!_subscribed)
        {
            _hotkey.Pressed += OnPressed;
            _subscribed = true;
        }

        try
        {
            if (_hotkey.TryRegister(gesture)) return true;
        }
        catch (Exception)
        {
            // Registration failures are reported, never fatal.
        }

        error = "Could not register shortcut";
        return false;
    }

    private void OnPressed(object? sender, EventArgs e) => _ = CaptureAsync();

    public async Task CaptureAsync(CancellationToken ct = default)
    {
        if (Interlocked.Exchange(ref _capturing, 1) == 1) return;

        try
        {
            var game = _targetProvider();
            if (game is null)
            {
                await SetStatusAsync("Select a game first");
                return;
            }

            Capturing?.Invoke(true);
            if (Capturing != null) await Task.Delay(160, ct);
            byte[]? png = null;
            try
            {
                png = await _capture.CaptureForegroundWindowAsync(ct);
            }
            catch (OperationCanceledException)
            {
                await SetStatusAsync("Screenshot canceled");
                return;
            }
            catch (Exception)
            {
                // Fall through to the snipping overlay.
            }

            if (png is null)
            {
                try
                {
                    _snipping.Open();
                }
                catch (Exception)
                {
                    await SetStatusAsync("Could not open Snipping Tool");
                    return;
                }

                try
                {
                    png = await _clipboard.WaitForPngAsync(SnippingTimeout, ct);
                }
                catch (OperationCanceledException)
                {
                    await SetStatusAsync("Screenshot canceled");
                    return;
                }

                if (png is null)
                {
                    await SetStatusAsync("Screenshot canceled");
                    return;
                }
            }

            await SaveAndReportAsync(game, png, ct);
        }
        catch (Exception ex)
        {
            await SetStatusAsync($"Capture failed: {ex.Message}");
        }
        finally
        {
            Interlocked.Exchange(ref _capturing, 0);
            Capturing?.Invoke(false);
        }
    }

    public async Task CaptureClipboardAsync(GameEntry? game, CancellationToken ct = default)
    {
        try
        {
            var target = game ?? _targetProvider();
            if (target is null)
            {
                await SetStatusAsync("Select a game first");
                return;
            }

            var png = _clipboard.TryReadPng();
            if (png is null)
            {
                await SetStatusAsync("No image on the clipboard");
                return;
            }

            await SaveAndReportAsync(target, png, ct);
        }
        catch (Exception ex)
        {
            await SetStatusAsync($"Capture failed: {ex.Message}");
        }
    }

    private async Task SaveAndReportAsync(GameEntry game, byte[] png, CancellationToken ct)
    {
        string? path;
        try
        {
            path = await RunOnUiAsync(() => _saveAsync(game, png));
        }
        catch (Exception ex)
        {
            await SetStatusAsync($"Could not save screenshot: {ex.Message}");
            return;
        }

        if (path is null)
        {
            await SetStatusAsync("Could not save screenshot");
            return;
        }

        await RunOnUiAsync(() =>
        {
            _status($"Screenshot saved: {path}");
            Saved?.Invoke(game.Id);
            _toast($"Screenshot saved: {game.Title}");
            return Task.CompletedTask;
        });
    }

    private Task SetStatusAsync(string status) =>
        RunOnUiAsync(() =>
        {
            _status(status);
            return Task.CompletedTask;
        });

    private static Task RunOnUiAsync(Func<Task> action)
    {
        if (Application.Current is null || Dispatcher.UIThread.CheckAccess())
            return action();

        var completion = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        Dispatcher.UIThread.Post(async () =>
        {
            try
            {
                await action();
                completion.TrySetResult(true);
            }
            catch (Exception ex)
            {
                completion.TrySetException(ex);
            }
        });
        return completion.Task;
    }

    private static Task<T> RunOnUiAsync<T>(Func<Task<T>> action)
    {
        if (Application.Current is null || Dispatcher.UIThread.CheckAccess())
            return action();

        var completion = new TaskCompletionSource<T>(TaskCreationOptions.RunContinuationsAsynchronously);
        Dispatcher.UIThread.Post(async () =>
        {
            try
            {
                completion.TrySetResult(await action());
            }
            catch (Exception ex)
            {
                completion.TrySetException(ex);
            }
        });
        return completion.Task;
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;

        if (_subscribed)
        {
            _hotkey.Pressed -= OnPressed;
            _subscribed = false;
        }

        _hotkey.Dispose();
        if (_clipboard is IDisposable disposable)
            disposable.Dispose();
    }
}
