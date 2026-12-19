namespace GameLauncher.Core.Capture;

public static class ScreenshotValidation
{
    public const int MinimumSide = 64;

    public static bool IsAcceptable(int width, int height, ReadOnlySpan<byte> bgraPixels, int stride)
    {
        if (width < MinimumSide || height < MinimumSide) return false;
        if (stride < width * 4 || bgraPixels.Length < stride * height) return false;

        var stepX = Math.Max(1, width / 32);
        var stepY = Math.Max(1, height / 32);

        long samples = 0;
        long dark = 0;
        long uniform = 0;
        byte firstB = 0, firstG = 0, firstR = 0;
        var hasFirst = false;

        for (var y = 0; y < height; y += stepY)
        for (var x = 0; x < width; x += stepX)
        {
            var offset = y * stride + x * 4;
            var b = bgraPixels[offset];
            var g = bgraPixels[offset + 1];
            var r = bgraPixels[offset + 2];

            samples++;
            if (b <= 8 && g <= 8 && r <= 8) dark++;

            if (!hasFirst)
            {
                firstB = b;
                firstG = g;
                firstR = r;
                hasFirst = true;
                uniform++;
            }
            else if (Math.Abs(b - firstB) <= 2 &&
                     Math.Abs(g - firstG) <= 2 &&
                     Math.Abs(r - firstR) <= 2)
            {
                uniform++;
            }
        }

        if (samples == 0 || dark == samples) return false;
        return uniform < samples * 0.98;
    }
}
