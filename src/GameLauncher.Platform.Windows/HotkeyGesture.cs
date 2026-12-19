using System.Windows.Forms;

namespace GameLauncher.Platform.Windows;

internal static class HotkeyGesture
{
    public const uint ModAlt = 0x0001;
    public const uint ModControl = 0x0002;
    public const uint ModShift = 0x0004;
    public const uint ModWin = 0x0008;

    public static bool TryParse(string gesture, out uint modifiers, out uint virtualKey)
    {
        modifiers = 0;
        virtualKey = 0;

        if (string.IsNullOrWhiteSpace(gesture)) return false;

        string? keyToken = null;
        foreach (var raw in gesture.Split('+', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            switch (raw.ToLowerInvariant())
            {
                case "ctrl":
                case "control":
                    modifiers |= ModControl;
                    break;
                case "alt":
                    modifiers |= ModAlt;
                    break;
                case "shift":
                    modifiers |= ModShift;
                    break;
                case "win":
                    modifiers |= ModWin;
                    break;
                default:
                    if (keyToken is not null) return false;
                    keyToken = raw;
                    break;
            }
        }

        if (modifiers == 0 || keyToken is null) return false;
        if (!Enum.TryParse<Keys>(keyToken, ignoreCase: true, out var key)) return false;
        if (key == Keys.None || (key & Keys.Modifiers) != 0) return false;
        if (key is Keys.LWin or Keys.RWin) return false;

        virtualKey = (uint)key;
        return true;
    }
}
