namespace GameLauncher.Core.Tests;

public sealed class TempLibrary : IDisposable
{
    public string Root { get; } = Path.Combine(Path.GetTempPath(), "gl-tests", Guid.NewGuid().ToString("N"));

    public TempLibrary() => Directory.CreateDirectory(Root);

    public string CreateFile(string relativePath, string content = "x")
    {
        var full = Path.Combine(Root, relativePath);
        Directory.CreateDirectory(Path.GetDirectoryName(full)!);
        File.WriteAllText(full, content);
        return full;
    }

    public void Dispose()
    {
        try { Directory.Delete(Root, recursive: true); } catch { }
    }
}
