using GameLauncher.Core.Models;

namespace GameLauncher.Core.Platform;

public interface IGameRunner
{
    Task LaunchAsync(GameEntry game, CancellationToken ct = default);
}
