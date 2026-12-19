using System.Drawing;
using System.Drawing.Imaging;
using GameLauncher.Platform.Windows;

namespace GameLauncher.Platform.Windows.Tests;

public sealed class WindowsImageEncoderTests
{
    [Fact]
    public void Downscales_long_side_to_1600_and_encodes_png()
    {
        using var source = new Bitmap(2400, 1200);
        using (var graphics = Graphics.FromImage(source))
            graphics.Clear(Color.CornflowerBlue);

        var png = WindowsImageEncoder.ToPng(source);
        using var decoded = Image.FromStream(new MemoryStream(png));

        Assert.Equal(new byte[] { 0x89, 0x50, 0x4E, 0x47 }, png.Take(4));
        Assert.Equal(1600, decoded.Width);
        Assert.Equal(800, decoded.Height);
    }

    [Fact]
    public void Keeps_images_below_the_limit()
    {
        using var source = new Bitmap(640, 360);

        var png = WindowsImageEncoder.ToPng(source);
        using var decoded = Image.FromStream(new MemoryStream(png));

        Assert.Equal(640, decoded.Width);
    }

    [Fact]
    public void Rejects_a_black_bitmap()
    {
        using var source = new Bitmap(640, 360);
        using (var graphics = Graphics.FromImage(source))
            graphics.Clear(Color.Black);

        Assert.False(WindowsImageEncoder.IsAcceptable(source));
    }

    [Fact]
    public void Rejects_a_uniform_24bpp_bitmap()
    {
        using var source = new Bitmap(640, 360, PixelFormat.Format24bppRgb);
        using (var graphics = Graphics.FromImage(source))
            graphics.Clear(Color.White);

        Assert.False(WindowsImageEncoder.IsAcceptable(source));
    }
}
