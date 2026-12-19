namespace GameLauncher.Core.Platform;

public interface IIconExtractor
{
    byte[]? ExtractPng(string exePath);
}
