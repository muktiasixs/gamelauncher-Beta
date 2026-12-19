using SkiaSharp;

namespace GameLauncher.App.Services;

internal static class ScreenshotEncoder
{
    public static byte[] Encode(byte[] input)
    {
        using var data = SKData.CreateCopy(input);
        using var codec = SKCodec.Create(data) ?? throw new InvalidDataException("Invalid image.");
        var info = codec.Info;
        if ((long)info.Width * info.Height > 80000000) throw new InvalidDataException("Image too large.");
        using var source = new SKBitmap(info.Width, info.Height);
        if (codec.GetPixels(source.Info, source.GetPixels()) != SKCodecResult.Success)
            throw new InvalidDataException("Incomplete image.");
        var scale = Math.Min(1d, 1280d / Math.Max(source.Width, source.Height));
        int Fit(int side) => Math.Max(1, (int)Math.Round(side * scale));
        using var resized = scale < 1
            ? source.Resize(new SKImageInfo(Fit(source.Width), Fit(source.Height)), SKFilterQuality.High)
                ?? throw new InvalidDataException("Image resize failed.")
            : null;
        using var encoded = (resized ?? source).Encode(SKEncodedImageFormat.Webp, 85)
            ?? throw new InvalidDataException("WebP encoding failed.");
        return encoded.ToArray();
    }
}
