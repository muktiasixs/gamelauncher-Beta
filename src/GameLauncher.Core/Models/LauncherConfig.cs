namespace GameLauncher.Core.Models;

public sealed class LauncherConfig
{
    public string? LastFolderPath { get; set; }
    public string? BackgroundPath { get; set; }
    public string Theme { get; set; } = "Dark";
    public string CaptureHotkey { get; set; } = "Ctrl+Alt+F12";
}
