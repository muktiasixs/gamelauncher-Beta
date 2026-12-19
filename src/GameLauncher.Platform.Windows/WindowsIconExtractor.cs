using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using GameLauncher.Core.Platform;

namespace GameLauncher.Platform.Windows;

public sealed class WindowsIconExtractor : IIconExtractor
{
    private const int IconSize = 64;

    public byte[]? ExtractPng(string exePath)
    {
        if (!File.Exists(exePath)) return null;

        try
        {
            using var icon = Icon.ExtractAssociatedIcon(exePath);
            if (icon is null) return null;

            using var source = icon.ToBitmap();
            using var scaled = new Bitmap(IconSize, IconSize);
            using (var graphics = Graphics.FromImage(scaled))
            {
                graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
                graphics.PixelOffsetMode = PixelOffsetMode.HighQuality;
                graphics.DrawImage(source, 0, 0, IconSize, IconSize);
            }

            using var stream = new MemoryStream();
            scaled.Save(stream, ImageFormat.Png);
            return stream.ToArray();
        }
        catch (Exception ex) when (ex is ArgumentException or IOException
            or UnauthorizedAccessException or ExternalException or OutOfMemoryException)
        {
            return null;
        }
    }
}
