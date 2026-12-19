namespace GameLauncher.Core.Platform;

public interface IClipboardImages
{
    Task<byte[]?> WaitForPngAsync(TimeSpan timeout, CancellationToken ct = default);
    byte[]? TryReadPng();
}
