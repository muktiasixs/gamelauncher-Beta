using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using GameLauncher.Core.Capture;

namespace GameLauncher.Platform.Windows;

internal static class WindowsImageEncoder
{
    public static byte[] ToPng(Bitmap source, int maxSide = 1600)
    {
        var longSide = Math.Max(source.Width, source.Height);
        Bitmap? scaled = null;

        try
        {
            var image = source;
            if (longSide > maxSide)
            {
                var ratio = (double)maxSide / longSide;
                var width = Math.Max(1, (int)Math.Round(source.Width * ratio));
                var height = Math.Max(1, (int)Math.Round(source.Height * ratio));
                scaled = new Bitmap(width, height, PixelFormat.Format32bppArgb);
                using var graphics = Graphics.FromImage(scaled);
                graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
                graphics.PixelOffsetMode = PixelOffsetMode.HighQuality;
                graphics.DrawImage(source, 0, 0, width, height);
                image = scaled;
            }

            using var stream = new MemoryStream();
            image.Save(stream, ImageFormat.Png);
            return stream.ToArray();
        }
        finally
        {
            scaled?.Dispose();
        }
    }

    public static bool IsAcceptable(Bitmap bitmap)
    {
        using var normalized = new Bitmap(bitmap.Width, bitmap.Height, PixelFormat.Format32bppArgb);
        using (var graphics = Graphics.FromImage(normalized))
            graphics.DrawImageUnscaled(bitmap, 0, 0);

        var data = normalized.LockBits(
            new Rectangle(0, 0, normalized.Width, normalized.Height),
            ImageLockMode.ReadOnly,
            PixelFormat.Format32bppArgb);

        try
        {
            var length = Math.Abs(data.Stride) * normalized.Height;
            var pixels = new byte[length];
            Marshal.Copy(data.Scan0, pixels, 0, length);
            return ScreenshotValidation.IsAcceptable(
                normalized.Width,
                normalized.Height,
                pixels,
                data.Stride);
        }
        finally
        {
            normalized.UnlockBits(data);
        }
    }
}
