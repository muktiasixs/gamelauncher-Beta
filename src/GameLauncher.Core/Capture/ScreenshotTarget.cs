using GameLauncher.Core.Models;

namespace GameLauncher.Core.Capture;

public static class ScreenshotTarget
{
    public static GameEntry? Resolve(GameEntry? lastLaunched, GameEntry? selected) =>
        lastLaunched ?? selected;
}
