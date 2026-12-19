using GameLauncher.Core.Capture;

namespace GameLauncher.Core.Tests.Capture;

public sealed class ScreenshotValidationTests
{
    [Fact]
    public void Rejects_images_smaller_than_64_pixels()
    {
        var pixels = new byte[32 * 32 * 4];
        Assert.False(ScreenshotValidation.IsAcceptable(32, 32, pixels, 32 * 4));
    }

    [Fact]
    public void Rejects_black_and_uniform_images()
    {
        var black = new byte[64 * 64 * 4];
        var white = Enumerable.Repeat((byte)255, 64 * 64 * 4).ToArray();

        Assert.False(ScreenshotValidation.IsAcceptable(64, 64, black, 64 * 4));
        Assert.False(ScreenshotValidation.IsAcceptable(64, 64, white, 64 * 4));
    }

    [Fact]
    public void Accepts_a_two_tone_image()
    {
        var pixels = new byte[64 * 64 * 4];
        for (var y = 0; y < 64; y++)
        for (var x = 0; x < 64; x++)
        {
            var value = x < 32 ? (byte)0 : (byte)255;
            var offset = y * 64 * 4 + x * 4;
            pixels[offset] = value;
            pixels[offset + 1] = value;
            pixels[offset + 2] = value;
            pixels[offset + 3] = 255;
        }

        Assert.True(ScreenshotValidation.IsAcceptable(64, 64, pixels, 64 * 4));
    }
}
