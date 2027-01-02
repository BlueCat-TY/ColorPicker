using System.Windows.Media;

namespace ColorPicker.App.Models;

public sealed record AccentColor(string Id, Color Light, Color Dark, string NameKey, bool DarkOnly = false);

public static class AccentColorCatalog
{
    public const string DefaultId = "green";

    public static IReadOnlyList<AccentColor> All { get; } =
    [
        new(DefaultId, Color.FromRgb(0x15, 0xAC, 0x70), Color.FromRgb(0x0D, 0xA8, 0x69), "AccentColorDefault"),
        new("mocha", Color.FromRgb(0x8A, 0x6A, 0x52), Color.FromRgb(0xB0, 0x8A, 0x6A), "AccentColorMocha"),
        new("grape", Color.FromRgb(0x83, 0x54, 0xB0), Color.FromRgb(0xA8, 0x7B, 0xD1), "AccentColorGrape"),
        new("berry", Color.FromRgb(0xA8, 0x54, 0x8C), Color.FromRgb(0xDC, 0x9F, 0xC0), "AccentColorBerry"),
        new("deep-navy", Color.FromRgb(0x23, 0x40, 0x8E), Color.FromRgb(0x6E, 0x93, 0xE0), "AccentColorDeepNavy")
    ];

    public static AccentColor Default => All[0];

    public static AccentColor Resolve(string? id)
    {
        if (string.IsNullOrWhiteSpace(id))
        {
            return Default;
        }

        var trimmed = id.Trim();
        foreach (var accent in All)
        {
            if (string.Equals(accent.Id, trimmed, StringComparison.OrdinalIgnoreCase))
            {
                return accent;
            }
        }

        return Default;
    }

    public static IReadOnlyList<AccentColor> Available(bool isDark) =>
        All.Where(accent => isDark || !accent.DarkOnly).ToArray();

    public static AccentColor ResolveForTheme(AccentColor accent, bool isDark) =>
        accent.DarkOnly && !isDark ? Default : accent;

    public static Color GetColor(AccentColor accent, bool isDark) => isDark ? accent.Dark : accent.Light;

    public static Color Shade(Color color, double amount)
    {
        var target = amount >= 0 ? Color.FromRgb(0, 0, 0) : Color.FromRgb(255, 255, 255);
        return Mix(color, target, Math.Abs(amount));
    }

    public static Color ResolveForeground(Color color) =>
        ContrastRatio(color, Colors.White) >= 2.0
            ? Colors.White
            : Color.FromRgb(0x1A, 0x1A, 0x1A);

    public static Color ResolveTextColor(Color color, Color background)
    {
        const double minContrast = 2.5;
        if (ContrastRatio(color, background) >= minContrast)
        {
            return color;
        }

        var target = RelativeLuminance(background) > 0.179
            ? Color.FromRgb(0, 0, 0)
            : Colors.White;
        var low = 0.0;
        var high = 1.0;
        for (var step = 0; step < 24; step++)
        {
            var mid = (low + high) / 2;
            var candidate = Mix(color, target, mid);
            if (ContrastRatio(candidate, background) >= minContrast)
            {
                high = mid;
            }
            else
            {
                low = mid;
            }
        }

        return Mix(color, target, high);
    }

    public static double ContrastRatio(Color first, Color second)
    {
        var firstLuminance = RelativeLuminance(first);
        var secondLuminance = RelativeLuminance(second);
        var lighter = Math.Max(firstLuminance, secondLuminance);
        var darker = Math.Min(firstLuminance, secondLuminance);
        return (lighter + 0.05) / (darker + 0.05);
    }

    private static Color Mix(Color baseColor, Color targetColor, double amount)
    {
        amount = Math.Clamp(amount, 0, 1);
        byte MixChannel(byte baseChannel, byte targetChannel) =>
            (byte)Math.Clamp((int)Math.Round(baseChannel + (targetChannel - baseChannel) * amount), 0, 255);
        return Color.FromRgb(
            MixChannel(baseColor.R, targetColor.R),
            MixChannel(baseColor.G, targetColor.G),
            MixChannel(baseColor.B, targetColor.B));
    }

    private static double RelativeLuminance(Color color) =>
        0.2126 * Linearize(color.R) + 0.7152 * Linearize(color.G) + 0.0722 * Linearize(color.B);

    private static double Linearize(byte channel)
    {
        var value = channel / 255.0;
        return value <= 0.04045
            ? value / 12.92
            : Math.Pow((value + 0.055) / 1.055, 2.4);
    }
}
