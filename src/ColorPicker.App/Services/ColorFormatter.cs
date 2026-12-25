using System.Globalization;
using System.Windows.Media;

namespace ColorPicker.App.Services;

public static class ColorFormatter
{
    public static string ToHex(Color color) =>
        $"#{color.R:X2}{color.G:X2}{color.B:X2}";

    public static string ToRgb(Color color) =>
        $"rgb({color.R}, {color.G}, {color.B})";

    public static string ToHsl(Color color)
    {
        var red = color.R / 255d;
        var green = color.G / 255d;
        var blue = color.B / 255d;
        var max = Math.Max(red, Math.Max(green, blue));
        var min = Math.Min(red, Math.Min(green, blue));
        var delta = max - min;
        var lightness = (max + min) / 2d;

        double hue;
        double saturation;
        if (delta == 0)
        {
            hue = 0;
            saturation = 0;
        }
        else
        {
            saturation = delta / (1d - Math.Abs(2d * lightness - 1d));
            hue = max switch
            {
                _ when max == red => 60d * (((green - blue) / delta) % 6d),
                _ when max == green => 60d * ((blue - red) / delta + 2d),
                _ => 60d * ((red - green) / delta + 4d)
            };
            if (hue < 0)
            {
                hue += 360d;
            }
        }

        return string.Format(
            CultureInfo.InvariantCulture,
            "hsl({0}, {1}%, {2}%)",
            (int)Math.Round(hue, MidpointRounding.AwayFromZero),
            (int)Math.Round(saturation * 100d, MidpointRounding.AwayFromZero),
            (int)Math.Round(lightness * 100d, MidpointRounding.AwayFromZero));
    }
}