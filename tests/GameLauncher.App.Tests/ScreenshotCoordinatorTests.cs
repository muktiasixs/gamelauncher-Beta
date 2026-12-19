using GameLauncher.App.Services;
using GameLauncher.Core.Models;
using GameLauncher.Core.Platform;

namespace GameLauncher.App.Tests;

public sealed class ScreenshotCoordinatorTests
{
    private static GameEntry Game(string id) => new(
        id, $"C:/lib/{id}/{id}.exe", $"{id}/{id}.exe", id, null, false,
        DateTimeOffset.UnixEpoch, null, null);

    private sealed class FakeHotkey : IGlobalHotkey
    {
        public bool RegisterResult { get; init; } = true;
        public int Calls { get; private set; }
        public event EventHandler? Pressed;

        public bool TryRegister(string gesture)
        {
            Calls++;
            return RegisterResult;
        }

        public void Press() => Pressed?.Invoke(this, EventArgs.Empty);
        public void Dispose() { }
    }

    private sealed class FakeCapture : IScreenCapture
    {
        private readonly byte[]? _png;
        public FakeCapture(byte[]? png) => _png = png;
        public int Calls { get; private set; }

        public Task<byte[]?> CaptureForegroundWindowAsync(CancellationToken ct = default)
        {
            Calls++;
            return Task.FromResult(_png);
        }
    }

    private sealed class FakeClipboard : IClipboardImages
    {
        private readonly byte[]? _waitResult;
        private readonly byte[]? _readResult;

        public FakeClipboard(byte[]? waitResult, byte[]? readResult = null)
        {
            _waitResult = waitResult;
            _readResult = readResult;
        }

        public int Waits { get; private set; }

        public Task<byte[]?> WaitForPngAsync(TimeSpan timeout, CancellationToken ct = default)
        {
            Waits++;
            return Task.FromResult(_waitResult);
        }

        public byte[]? TryReadPng() => _readResult;
    }

    private sealed class FakeSnipping : ISnippingTool
    {
        public bool Opened { get; private set; }
        public void Open() => Opened = true;
    }

    [Fact]
    public async Task Capture_saves_image_and_reports_success()
    {
        var game = Game("GameA");
        var capture = new FakeCapture(new byte[] { 1, 2, 3 });
        string? saved = null;
        string? status = null;
        string? toast = null;
        var save = (GameEntry _, byte[] bytes) =>
        {
            saved = "C:/lib/GameA/screenshot.png";
            return Task.FromResult<string?>(saved);
        };
        var coordinator = new ScreenshotCoordinator(
            new FakeHotkey(), capture, new FakeClipboard(null), new FakeSnipping(),
            () => game, save, value => status = value, value => toast = value);

        await coordinator.CaptureAsync();

        Assert.NotNull(saved);
        Assert.Equal(1, capture.Calls);
        Assert.Contains("Screenshot saved", status);
        Assert.Contains("Screenshot saved: GameA", toast);
    }

    [Fact]
    public async Task Failed_capture_opens_snipping_and_saves_clipboard_image()
    {
        var game = Game("GameA");
        var capture = new FakeCapture(null);
        var clipboard = new FakeClipboard(new byte[] { 4, 5, 6 });
        var snipping = new FakeSnipping();
        string? saved = null;
        var coordinator = new ScreenshotCoordinator(
            new FakeHotkey(), capture, clipboard, snipping,
            () => game,
            (_, bytes) =>
            {
                saved = "C:/lib/GameA/screenshot.png";
                return Task.FromResult<string?>(saved);
            },
            _ => { }, _ => { });

        await coordinator.CaptureAsync();

        Assert.True(snipping.Opened);
        Assert.Equal(1, clipboard.Waits);
        Assert.NotNull(saved);
    }

    [Fact]
    public async Task Cancelled_snipping_writes_nothing()
    {
        var game = Game("GameA");
        var capture = new FakeCapture(null);
        var snipping = new FakeSnipping();
        var saved = false;
        string? status = null;
        var coordinator = new ScreenshotCoordinator(
            new FakeHotkey(), capture, new FakeClipboard(null), snipping,
            () => game,
            (_, _) =>
            {
                saved = true;
                return Task.FromResult<string?>("unexpected");
            },
            value => status = value, _ => { });

        await coordinator.CaptureAsync();

        Assert.True(snipping.Opened);
        Assert.False(saved);
        Assert.Contains("canceled", status);
    }

    [Fact]
    public async Task No_target_reports_choose_game()
    {
        var capture = new FakeCapture(new byte[] { 1 });
        string? status = null;
        var coordinator = new ScreenshotCoordinator(
            new FakeHotkey(), capture, new FakeClipboard(null), new FakeSnipping(),
            () => null,
            (_, _) => Task.FromResult<string?>("unexpected"),
            value => status = value, _ => { });

        await coordinator.CaptureAsync();

        Assert.Equal(0, capture.Calls);
        Assert.Contains("Select a game first", status);
    }

    [Fact]
    public void Hotkey_conflict_returns_false_and_error()
    {
        var coordinator = new ScreenshotCoordinator(
            new FakeHotkey { RegisterResult = false },
            new FakeCapture(null),
            new FakeClipboard(null),
            new FakeSnipping(),
            () => null,
            (_, _) => Task.FromResult<string?>(null),
            _ => { }, _ => { });

        Assert.False(coordinator.TryStart("Ctrl+Alt+F12", out var error));
        Assert.Contains("Could not register shortcut", error);
    }

    [Fact]
    public async Task Clipboard_capture_uses_the_supplied_game()
    {
        var selected = Game("Selected");
        var read = new byte[] { 7, 8, 9 };
        string? saved = null;
        var coordinator = new ScreenshotCoordinator(
            new FakeHotkey(),
            new FakeCapture(null),
            new FakeClipboard(null, read),
            new FakeSnipping(),
            () => Game("Last"),
            (game, bytes) =>
            {
                saved = $"{game.Id}:{bytes.Length}";
                return Task.FromResult<string?>("C:/lib/Selected/screenshot.png");
            },
            _ => { }, _ => { });

        await coordinator.CaptureClipboardAsync(selected);

        Assert.Equal("Selected:3", saved);
    }
}
