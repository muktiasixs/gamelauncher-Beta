namespace GameLauncher.Core.Models;

public enum GameKind
{
    Executable,
    Shortcut
}

public sealed record ScannedGame(
    string AbsolutePath,
    string RelativePath,
    string Title,
    GameKind Kind,
    string GameDirectory = "");
