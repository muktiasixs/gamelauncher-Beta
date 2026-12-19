using GameLauncher.Platform.Windows;

namespace GameLauncher.Platform.Windows.Tests;

public sealed class HotkeyGestureTests
{
    [Fact]
    public void Parses_ctrl_alt_f12()
    {
        Assert.True(HotkeyGesture.TryParse("Ctrl+Alt+F12", out var modifiers, out var virtualKey));
        Assert.Equal(HotkeyGesture.ModControl | HotkeyGesture.ModAlt, modifiers);
        Assert.Equal(0x7Bu, virtualKey);
    }

    [Fact]
    public void Parses_case_and_spaces()
    {
        Assert.True(HotkeyGesture.TryParse(" ctrl + alt + f12 ", out var modifiers, out var virtualKey));
        Assert.Equal(HotkeyGesture.ModControl | HotkeyGesture.ModAlt, modifiers);
        Assert.Equal(0x7Bu, virtualKey);
    }

    [Fact]
    public void Rejects_missing_or_unknown_keys()
    {
        Assert.False(HotkeyGesture.TryParse("Ctrl+Alt", out _, out _));
        Assert.False(HotkeyGesture.TryParse("Ctrl+Alt+NotAKey", out _, out _));
    }

    [Fact]
    public void TryRegister_returns_false_for_invalid_gesture()
    {
        using var hotkey = new WindowsGlobalHotkey();

        Assert.False(hotkey.TryRegister("nonsense"));
    }
}
