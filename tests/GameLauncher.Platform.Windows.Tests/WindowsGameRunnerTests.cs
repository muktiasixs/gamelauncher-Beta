using GameLauncher.Core.Models;
using GameLauncher.Platform.Windows;

namespace GameLauncher.Platform.Windows.Tests;

public sealed class WindowsGameRunnerTests
{
    private static GameEntry Game(string path) => new(
        "id", path, "GameA/GameA.exe", "GameA", null, false, DateTimeOffset.UnixEpoch, null, null);

    [Fact]
    public void CreateStartInfo_uses_shell_execute_in_game_folder()
    {
        var path = @"C:\game\GameA\GameA.exe";

        var info = WindowsGameRunner.CreateStartInfo(Game(path));

        Assert.Equal(path, info.FileName);
        Assert.True(info.UseShellExecute);
        Assert.Equal(@"C:\game\GameA", info.WorkingDirectory);
    }

    [Fact]
    public async Task Launch_throws_for_missing_file()
    {
        var path = Path.Combine(Path.GetTempPath(), "gl-tests", Guid.NewGuid().ToString("N"), "missing.exe");

        await Assert.ThrowsAsync<FileNotFoundException>(() => new WindowsGameRunner().LaunchAsync(Game(path)));
    }
}
