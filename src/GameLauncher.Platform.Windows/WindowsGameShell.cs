using System.Diagnostics;
using GameLauncher.Core.Platform;

namespace GameLauncher.Platform.Windows;

public sealed class WindowsGameShell : IGameShell
{
    public void OpenFolder(string path) => Process.Start(CreateStartInfo(path));

    internal static ProcessStartInfo CreateStartInfo(string path) => new(path)
    {
        UseShellExecute = true
    };
}
