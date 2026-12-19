using System.Diagnostics;
using GameLauncher.Core.Platform;

namespace GameLauncher.Platform.Windows;

public sealed class WindowsSnippingTool : ISnippingTool
{
    public void Open() => Process.Start(new ProcessStartInfo("ms-screenclip:")
    {
        UseShellExecute = true
    });
}
