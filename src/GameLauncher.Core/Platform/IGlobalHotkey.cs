namespace GameLauncher.Core.Platform;

public interface IGlobalHotkey : IDisposable
{
    bool TryRegister(string gesture);
    event EventHandler? Pressed;
}
