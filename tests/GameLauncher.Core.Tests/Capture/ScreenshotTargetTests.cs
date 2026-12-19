using GameLauncher.Core.Capture;
using GameLauncher.Core.Models;

namespace GameLauncher.Core.Tests.Capture;

public sealed class ScreenshotTargetTests
{
    private static GameEntry Game(string id) => new(
        id, $"C:/lib/{id}/{id}.exe", $"{id}/{id}.exe", id, null, false,
        DateTimeOffset.UnixEpoch, null, null);

    [Fact]
    public void Prefers_last_launched_then_selected()
    {
        var last = Game("Last");
        var selected = Game("Selected");

        Assert.Equal("Last", ScreenshotTarget.Resolve(last, selected)!.Id);
        Assert.Equal("Selected", ScreenshotTarget.Resolve(null, selected)!.Id);
        Assert.Null(ScreenshotTarget.Resolve(null, null));
    }
}
