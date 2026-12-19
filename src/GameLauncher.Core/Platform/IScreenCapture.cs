namespace GameLauncher.Core.Platform;

public interface IScreenCapture
{
    Task<byte[]?> CaptureForegroundWindowAsync(CancellationToken ct = default);
}
