using Avalonia.Media;

namespace GameLauncher.App.ViewModels;

public static class PlaceholderVisuals
{
    public static Color ColorFor(string title)
    {
        var hash = 2166136261u;
        foreach (var c in title)
        {
            hash ^= c;
            hash *= 16777619u;
        }

        var hue = hash % 360u;
        return FromHsl(hue / 360d, 0.55, 0.42);
    }

    public static string Initials(string title)
    {
        var initials = new System.Text.StringBuilder(2);
        var startOfWord = true;

        foreach (var c in title)
        {
            if (!char.IsLetter(c))
            {
                startOfWord = true;
                continue;
            }

            if (startOfWord && initials.Length < 2)
                initials.Append(char.ToUpperInvariant(c));

            startOfWord = false;
        }

        return initials.Length == 0 ? "?" : initials.ToString();
    }

    private static Color FromHsl(double h, double s, double l)
    {
        var c = (1 - Math.Abs(2 * l - 1)) * s;
        var x = c * (1 - Math.Abs(h * 6 % 2 - 1));
        var m = l - c / 2;

        double r, g, b;
        var sector = (int)Math.Floor(h * 6) % 6;
        switch (sector)
        {
            case 0: r = c; g = x; b = 0; break;
            case 1: r = x; g = c; b = 0; break;
            case 2: r = 0; g = c; b = x; break;
            case 3: r = 0; g = x; b = c; break;
            case 4: r = x; g = 0; b = c; break;
            default: r = c; g = 0; b = x; break;
        }

        return Color.FromRgb(
            (byte)Math.Round((r + m) * 255),
            (byte)Math.Round((g + m) * 255),
            (byte)Math.Round((b + m) * 255));
    }
}
