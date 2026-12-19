using GameLauncher.Platform.Windows;

namespace GameLauncher.Platform.Windows.Tests;

public sealed class WindowsGameShellTests
{
    [Fact]
    public void CreateStartInfo_opens_folder_with_shell_execute()
    {
        var path = @"C:\game\GameA";

        var info = WindowsGameShell.CreateStartInfo(path);

        Assert.Equal(path, info.FileName);
        Assert.True(info.UseShellExecute);
    }
}
