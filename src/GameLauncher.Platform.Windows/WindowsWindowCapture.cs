using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using GameLauncher.Core.Platform;

namespace GameLauncher.Platform.Windows;

public sealed class WindowsWindowCapture : IScreenCapture
{
    private const int DwmwaExtendedFrameBounds = 9;
    private const uint PwRenderFullContent = 2;

    public Func<IntPtr>? TargetWindow { get; set; }
    public Task<byte[]?> CaptureForegroundWindowAsync(CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();
        var handle = TargetWindow?.Invoke() ?? GetForegroundWindow();
        return Task.Run(() => Capture(handle), ct);
    }

    private static byte[]? Capture(IntPtr hwnd)
    {
        try
        {

            if (hwnd == IntPtr.Zero || !IsWindowVisible(hwnd)) return null;

            GetWindowThreadProcessId(hwnd, out var processId);
            if (processId == (uint)Environment.ProcessId) return null;

            Rect rect;
            if (DwmGetWindowAttribute(
                    hwnd,
                    DwmwaExtendedFrameBounds,
                    out rect,
                    Marshal.SizeOf<Rect>()) != 0)
            {
                if (!GetWindowRect(hwnd, out rect)) return null;
            }

            var width = rect.Right - rect.Left;
            var height = rect.Bottom - rect.Top;
            if (width < 1 || height < 1) return null;

            using var bitmap = new Bitmap(width, height, PixelFormat.Format32bppRgb);
            using var graphics = Graphics.FromImage(bitmap);
            var hdc = graphics.GetHdc();

            try
            {
                if (!PrintWindow(hwnd, hdc, PwRenderFullContent)) return null;
            }
            finally
            {
                graphics.ReleaseHdc(hdc);
            }

            if (!WindowsImageEncoder.IsAcceptable(bitmap)) return null;
            return WindowsImageEncoder.ToPng(bitmap);
        }
        catch (Exception ex) when (ex is ArgumentException or IOException
            or UnauthorizedAccessException or ExternalException)
        {
            return null;
        }
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct Rect
    {
        public int Left;
        public int Top;
        public int Right;
        public int Bottom;
    }

    [DllImport("user32.dll")]
    private static extern IntPtr GetForegroundWindow();

    [DllImport("user32.dll")]
    private static extern bool IsWindowVisible(IntPtr hWnd);

    [DllImport("user32.dll")]
    private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint processId);

    [DllImport("user32.dll")]
    private static extern bool GetWindowRect(IntPtr hWnd, out Rect rect);

    [DllImport("user32.dll")]
    private static extern bool PrintWindow(IntPtr hWnd, IntPtr hdcBlt, uint flags);

    [DllImport("dwmapi.dll")]
    private static extern int DwmGetWindowAttribute(
        IntPtr hWnd,
        int attribute,
        out Rect value,
        int size);
}
