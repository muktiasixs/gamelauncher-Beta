using GameLauncher.Platform.Windows;

namespace GameLauncher.Platform.Windows.Tests;

public sealed class WindowsIconExtractorTests
{
    [Fact]
    public void Missing_exe_returns_null()
    {
        var missing = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".exe");

        Assert.Null(new WindowsIconExtractor().ExtractPng(missing));
    }

    [Fact]
    public void Extracts_png_from_process_executable()
    {
        var exe = Environment.ProcessPath;
        Assert.False(string.IsNullOrEmpty(exe));
        Assert.True(File.Exists(exe));

        var bytes = new WindowsIconExtractor().ExtractPng(exe!);

        Assert.NotNull(bytes);
        Assert.True(bytes!.Length > 8);
        Assert.Equal(new byte[] { 0x89, 0x50, 0x4E, 0x47 }, bytes[..4]);
    }
}
