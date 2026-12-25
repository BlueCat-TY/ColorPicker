using System.Globalization;
using System.Text.RegularExpressions;
using System.Windows.Media;

namespace ColorPicker.App.Services;

public static partial class ColorParser
{
    [GeneratedRegex(@"^#?([0-9A-Fa-f]{3}|[0-9A-Fa-f]{6})$", RegexOptions.CultureInvariant)]
    private static partial Regex HexRegex();

    [GeneratedRegex(@"^rgb\(\s*(\d{1,3})\s*,\s*(\d{1,3})\s*,\s*(\d{1,3})\s*\)$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex RgbRegex();

    [GeneratedRegex(@"^hsl\(\s*(\d+(?:\.\d+)?)\s*,\s*(\d+(?:\.\d+)?)%\s*,\s*(\d+(?:\.\d+)?)%\s*\)$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex HslRegex();

    public static bool TryParse(string? value, out Color color)
    {
        color = default;
        if (string.IsNullOrWhiteSpace(value))
        {
            return false;
        }

        var text = value.Trim();
        var hexMatch = HexRegex().Match(text);
        if (hexMatch.Success)
        {
            return TryParseHex(hexMatch.Groups[1].Value, out color);
        }

        var rgbMatch = RgbRegex().Match(text);
        if (rgbMatch.Success)
        {
            var red = int.Parse(rgbMatch.Groups[1].Value, CultureInfo.InvariantCulture);
            var green = int.Parse(rgbMatch.Groups[2].Value, CultureInfo.InvariantCulture);
            var blue = int.Parse(rgbMatch.Groups[3].Value, CultureInfo.InvariantCulture);
            if (red > 255 || green > 255 || blue > 255)
            {
                return false;
            }

            color = Color.FromRgb((byte)red, (byte)green, (byte)blue);
            return true;
        }

        var hslMatch = HslRegex().Match(text);
        if (hslMatch.Success)
        {
            var hue = double.Parse(hslMatch.Groups[1].Value, CultureInfo.InvariantCulture);
            var saturation = double.Parse(hslMatch.Groups[2].Value, CultureInfo.InvariantCulture) / 100d;
            var lightness = double.Parse(hslMatch.Groups[3].Value, CultureInfo.InvariantCulture) / 100d;
            if (saturation is < 0 or > 1 || lightness is < 0 or > 1)
            {
                return false;
            }

            color = FromHsl(hue, saturation, lightness);
            return true;
        }

        return false;
    }

    private static bool TryParseHex(string value, out Color color)
    {
        if (value.Length == 3)
        {
            value = string.Concat(value.Select(character => $"{character}{character}"));
        }

        var red = Convert.ToByte(value[..2], 16);
        var green = Convert.ToByte(value.Substring(2, 2), 16);
        var blue = Convert.ToByte(value.Substring(4, 2), 16);
        color = Color.FromRgb(red, green, blue);
        return true;
    }

    private static Color FromHsl(double hue, double saturation, double lightness)
    {
        hue = ((hue % 360d) + 360d) % 360d;
        var chroma = (1d - Math.Abs(2d * lightness - 1d)) * saturation;
        var secondary = chroma * (1d - Math.Abs((hue / 60d) % 2d - 1d));
        var match = lightness - chroma / 2d;

        var (red, green, blue) = hue switch
        {
            < 60 => (chroma, secondary, 0d),
            < 120 => (secondary, chroma, 0d),
            < 180 => (0d, chroma, secondary),
            < 240 => (0d, secondary, chroma),
            < 300 => (secondary, 0d, chroma),
            _ => (chroma, 0d, secondary)
        };

        return Color.FromRgb(
            ToByte(red + match),
            ToByte(green + match),
            ToByte(blue + match));
    }

    private static byte ToByte(double value) =>
        (byte)Math.Clamp((int)Math.Round(value * 255d, MidpointRounding.AwayFromZero), 0, 255);
}