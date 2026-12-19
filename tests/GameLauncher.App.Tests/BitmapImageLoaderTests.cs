using GameLauncher.App.Services;

namespace GameLauncher.App.Tests;

public sealed class BitmapImageLoaderTests
{
    [Fact]
    public void BitmapImageLoader_reloads_after_the_same_path_changes()
    {
        var path = Path.Combine(
            Path.GetTempPath(),
            "gl-tests",
            Guid.NewGuid().ToString("N") + ".png");
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);

        try
        {
            File.WriteAllBytes(path, new byte[] { 1 });
            var calls = 0;
            var loader = new BitmapImageLoader(_ =>
            {
                calls++;
                return null;
            });

            Assert.Null(loader.Load(path));
            Assert.Null(loader.Load(path));
            Assert.Equal(1, calls);

            File.WriteAllBytes(path, new byte[] { 2 });
            File.SetLastWriteTimeUtc(path, DateTime.UtcNow.AddSeconds(1));

            Assert.Null(loader.Load(path));
            Assert.Equal(2, calls);
        }
        finally
        {
            File.Delete(path);
        }
    }
}
