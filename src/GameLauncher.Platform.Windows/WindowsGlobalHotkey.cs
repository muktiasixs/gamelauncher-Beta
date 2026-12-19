using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using GameLauncher.Core.Platform;

namespace GameLauncher.Platform.Windows;

public sealed class WindowsGlobalHotkey : IGlobalHotkey
{
    private const int HotkeyId = 0x474C;
    private const int WmHotkey = 0x0312;

    private HotkeyWindow? _window;
    private bool _registered;
    private bool _disposed;

    public event EventHandler? Pressed;

    public WindowsGlobalHotkey()
    {
        try
        {
            _window = new HotkeyWindow();
            _window.Pressed += OnPressed;
        }
        catch (Exception ex) when (ex is Win32Exception or InvalidOperationException)
        {
            _window = null;
        }
    }

    public bool TryRegister(string gesture)
    {
        if (_disposed) return false;

        Unregister();
        if (_window is null) return false;
        if (!HotkeyGesture.TryParse(gesture, out var modifiers, out var virtualKey)) return false;

        try
        {
            _registered = RegisterHotKey(_window.Handle, HotkeyId, modifiers, virtualKey);
        }
        catch (Exception ex) when (ex is Win32Exception or InvalidOperationException)
        {
            _registered = false;
        }

        return _registered;
    }

    private void OnPressed(object? sender, EventArgs e) => Pressed?.Invoke(this, EventArgs.Empty);

    public void Unregister()
    {
        if (!_registered || _window is null) return;

        UnregisterHotKey(_window.Handle, HotkeyId);
        _registered = false;
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;

        Unregister();
        if (_window is not null)
        {
            _window.Pressed -= OnPressed;
            _window.DestroyHandle();
            _window = null;
        }
    }

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool UnregisterHotKey(IntPtr hWnd, int id);

    private sealed class HotkeyWindow : NativeWindow
    {
        public event EventHandler? Pressed;

        public HotkeyWindow()
        {
            CreateHandle(new CreateParams
            {
                Caption = "GameLauncherHotkey",
                X = -1,
                Y = -1,
                Width = 1,
                Height = 1
            });
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == WmHotkey && m.WParam.ToInt32() == HotkeyId)
                Pressed?.Invoke(this, EventArgs.Empty);

            base.WndProc(ref m);
        }
    }
}
