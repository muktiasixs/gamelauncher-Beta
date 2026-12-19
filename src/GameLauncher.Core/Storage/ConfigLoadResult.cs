using GameLauncher.Core.Models;

namespace GameLauncher.Core.Storage;

public sealed record ConfigLoadResult(
    LauncherConfig Config,
    IReadOnlyList<string> LegacyFavoritePaths);
