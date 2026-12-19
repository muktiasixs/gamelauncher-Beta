using Avalonia.Media.Imaging;

namespace GameLauncher.App.Services;

public interface IImageLoader
{
    Bitmap? Load(string? path);
}
