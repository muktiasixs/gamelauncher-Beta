using System.Diagnostics;
using GameLauncher.Core.Models;
using GameLauncher.Core.Platform;

namespace GameLauncher.Platform.Windows;

public sealed class WindowsGameRunner : IGameRunner
{
    public event Action<GameEntry, Process>? Started;
    public Task LaunchAsync(GameEntry game, CancellationToken ct = default)
    {
        if (!File.Exists(game.AbsolutePath))
            throw new FileNotFoundException("Game file not found.", game.AbsolutePath);

        if (Process.Start(CreateStartInfo(game)) is {} process) Started?.Invoke(game,process);
        return Task.CompletedTask;
    }

    internal static ProcessStartInfo CreateStartInfo(GameEntry game) => new(game.AbsolutePath)
    {
        UseShellExecute = true,
        WorkingDirectory = Path.GetDirectoryName(game.AbsolutePath) ?? string.Empty
    };
}
