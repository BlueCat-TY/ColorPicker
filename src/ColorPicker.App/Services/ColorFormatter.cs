using System.Globalization;
using System.Windows.Media;
using ColorPicker.App.Models;

namespace ColorPicker.App.Services;

public static class ColorFormatter
{
    public static string Format(Color color, string format) => format switch
    {
        "RGB" => ToRgb(color),
        "HSL" => ToHsl(color),
        "HSB" => ToHsb(color),
        "HWB" => ToHwb(color),
        "CMYK" => ToCmyk(color),
        "OKLCH" => ToOklch(color),
        "HSV" => ToHsb(color),
        "HSVA" => ToHsva(color),
        "RGBA" => ToRgba(color),
        "HEXA" => ToHexa(color),
        "HSLA" => ToHsla(color),
        "LAB" => ToLab(color),
        "LCH" => ToLch(color),
        "XYZ" => ToXyz(color),
        "YUV" => ToYuv(color),
        "YCbCr" => ToYCbCr(color),
        "CMY" => ToCmy(color),
        "GRAY" => ToGray(color),
        "ANSI16" or "ANSI256" => ToHex(color),
        _ => ToHex(color)
    };

    public static string CopyLabelKey(string format) => format switch
    {
        "RGB" => "CopyRgb",
        "HSL" => "CopyHsl",
        "HSB" => "CopyHsb",
        "HWB" => "CopyHwb",
        "CMYK" => "CopyCmyk",
        "OKLCH" => "CopyOklch",
        _ => "CopyHex"
    };

    public static string ToHex(Color color) =>
        $"#{color.R:X2}{color.G:X2}{color.B:X2}";

    public static string ToRgb(Color color) =>
        $"rgb({color.R}, {color.G}, {color.B})";

    public static string ToHsl(Color color)
    {
        var (red, green, blue, max, min, delta) = Channels(color);
        var hue = Hue(red, green, blue, max, delta);
        var lightness = (max + min) / 2d;

        double saturation;
        if (delta == 0)
        {
            saturation = 0;
        }
        else
        {
            saturation = delta / (1d - Math.Abs(2d * lightness - 1d));
        }

        return string.Format(
            CultureInfo.InvariantCulture,
            "hsl({0}, {1}%, {2}%)",
            (int)Math.Round(hue, MidpointRounding.AwayFromZero),
            (int)Math.Round(saturation * 100d, MidpointRounding.AwayFromZero),
            (int)Math.Round(lightness * 100d, MidpointRounding.AwayFromZero));
    }

    public static string ToHsb(Color color)
    {
        var (red, green, blue, max, min, delta) = Channels(color);
        var hue = Hue(red, green, blue, max, delta);
        var saturation = max == 0 ? 0 : delta / max;

        return string.Format(
            CultureInfo.InvariantCulture,
            "hsb({0}, {1}%, {2}%)",
            (int)Math.Round(hue, MidpointRounding.AwayFromZero),
            (int)Math.Round(saturation * 100d, MidpointRounding.AwayFromZero),
            (int)Math.Round(max * 100d, MidpointRounding.AwayFromZero));
    }

    public static string ToHwb(Color color)
    {
        var (red, green, blue, max, min, delta) = Channels(color);
        var hue = Hue(red, green, blue, max, delta);
        var whiteness = min * 100d;
        var blackness = (1d - max) * 100d;

        return string.Format(
            CultureInfo.InvariantCulture,
            "hwb({0} {1}% {2}%)",
            (int)Math.Round(hue, MidpointRounding.AwayFromZero),
            (int)Math.Round(whiteness, MidpointRounding.AwayFromZero),
            (int)Math.Round(blackness, MidpointRounding.AwayFromZero));
    }

    public static string ToCmyk(Color color)
    {
        var (red, green, blue, max, _, _) = Channels(color);
        var key = 1d - max;
        double cyan;
        double magenta;
        double yellow;
        if (key >= 1d)
        {
            cyan = 0;
            magenta = 0;
            yellow = 0;
        }
        else
        {
            var denominator = 1d - key;
            cyan = (1d - red - key) / denominator;
            magenta = (1d - green - key) / denominator;
            yellow = (1d - blue - key) / denominator;
        }

        return string.Format(
            CultureInfo.InvariantCulture,
            "cmyk({0}%, {1}%, {2}%, {3}%)",
            (int)Math.Round(cyan * 100d, MidpointRounding.AwayFromZero),
            (int)Math.Round(magenta * 100d, MidpointRounding.AwayFromZero),
            (int)Math.Round(yellow * 100d, MidpointRounding.AwayFromZero),
            (int)Math.Round(key * 100d, MidpointRounding.AwayFromZero));
    }

    public static string ToOklch(Color color)
    {
        static double Linearize(byte channel)
        {
            var value = channel / 255d;
            return value <= 0.04045
                ? value / 12.92
                : Math.Pow((value + 0.055) / 1.055, 2.4);
        }

        var red = Linearize(color.R);
        var green = Linearize(color.G);
        var blue = Linearize(color.B);

        var l = Math.Cbrt(0.4122214708 * red + 0.5363325363 * green + 0.0514459929 * blue);
        var m = Math.Cbrt(0.2119034982 * red + 0.6806995451 * green + 0.1073969566 * blue);
        var s = Math.Cbrt(0.0883024619 * red + 0.2817188376 * green + 0.6299787005 * blue);

        var lightness = 0.2104542553 * l + 0.7936177850 * m - 0.0040720468 * s;
        var a = 1.9779984951 * l - 2.4285922050 * m + 0.4505937099 * s;
        var b = 0.0259040371 * l + 0.7827717662 * m - 0.8086757660 * s;
        var chroma = Math.Sqrt(a * a + b * b);
        var hue = chroma < 1e-6
            ? 0
            : Math.Atan2(b, a) * 180d / Math.PI;
        if (hue < 0)
        {
            hue += 360d;
        }

        return string.Format(
            CultureInfo.InvariantCulture,
            "oklch({0:0.000} {1:0.000} {2})",
            lightness,
            chroma,
            (int)Math.Round(hue, MidpointRounding.AwayFromZero));
    }

    private static (double Red, double Green, double Blue, double Max, double Min, double Delta) Channels(Color color)
    {
        var red = color.R / 255d;
        var green = color.G / 255d;
        var blue = color.B / 255d;
        var max = Math.Max(red, Math.Max(green, blue));
        var min = Math.Min(red, Math.Min(green, blue));
        return (red, green, blue, max, min, max - min);
    }

    private static double Hue(double red, double green, double blue, double max, double delta)
    {
        if (delta == 0)
        {
            return 0;
        }

        var hue = max switch
        {
            _ when max == red => 60d * (((green - blue) / delta) % 6d),
            _ when max == green => 60d * ((blue - red) / delta + 2d),
            _ => 60d * ((red - green) / delta + 4d)
        };
        return hue < 0 ? hue + 360d : hue;
    }

    private static string ToHsva(Color color)
    {
        var (red, green, blue, max, min, delta) = Channels(color);
        var hue = Hue(red, green, blue, max, delta);
        var saturation = max == 0 ? 0 : delta / max;
        return string.Format(
            CultureInfo.InvariantCulture,
            "hsva({0}, {1}%, {2}%, 1)",
            (int)Math.Round(hue, MidpointRounding.AwayFromZero),
            (int)Math.Round(saturation * 100d, MidpointRounding.AwayFromZero),
            (int)Math.Round(max * 100d, MidpointRounding.AwayFromZero));
    }

    private static string ToRgba(Color color) =>
        $"rgba({color.R}, {color.G}, {color.B}, 1)";

    private static string ToHexa(Color color) =>
        $"{ToHex(color)}FF";

    private static string ToHsla(Color color)
    {
        var hsl = ToHsl(color);
        return hsl[..^1] + ", 1)";
    }

    private static string ToCmy(Color color)
    {
        var (red, green, blue, _, _, _) = Channels(color);
        return string.Format(
            CultureInfo.InvariantCulture,
            "cmy({0}%, {1}%, {2}%)",
            (int)Math.Round((1d - red) * 100d, MidpointRounding.AwayFromZero),
            (int)Math.Round((1d - green) * 100d, MidpointRounding.AwayFromZero),
            (int)Math.Round((1d - blue) * 100d, MidpointRounding.AwayFromZero));
    }

    private static string ToGray(Color color)
    {
        var gray = (int)Math.Round(
            (0.2126 * color.R + 0.7152 * color.G + 0.0722 * color.B),
            MidpointRounding.AwayFromZero);
        return $"gray({gray}%)";
    }

    private static string ToOklab(Color color)
    {
        static double Linearize(byte channel)
        {
            var value = channel / 255d;
            return value <= 0.04045 ? value / 12.92 : Math.Pow((value + 0.055) / 1.055, 2.4);
        }

        var red = Linearize(color.R);
        var green = Linearize(color.G);
        var blue = Linearize(color.B);
        var l = Math.Cbrt(0.4122214708 * red + 0.5363325363 * green + 0.0514459929 * blue);
        var m = Math.Cbrt(0.2119034982 * red + 0.6806995451 * green + 0.1073969566 * blue);
        var s = Math.Cbrt(0.0883024619 * red + 0.2817188376 * green + 0.6299787005 * blue);
        return string.Format(
            CultureInfo.InvariantCulture,
            "oklab({0:0.000} {1:0.000} {2:0.000})",
            0.2104542553 * l + 0.7936177850 * m - 0.0040720468 * s,
            1.9779984951 * l - 2.4285922050 * m + 0.4505937099 * s,
            0.0259040371 * l + 0.7827717662 * m - 0.8086757660 * s);
    }

    private static string ToLab(Color color)
    {
        static double Linearize(byte channel)
        {
            var value = channel / 255d;
            return value <= 0.04045 ? value / 12.92 : Math.Pow((value + 0.055) / 1.055, 2.4);
        }

        static double Forward(double value) =>
            value > 0.008856 ? Math.Cbrt(value) : 7.787 * value + 16d / 116d;

        var red = Linearize(color.R);
        var green = Linearize(color.G);
        var blue = Linearize(color.B);
        var x = Forward((0.4124564 * red + 0.3575761 * green + 0.1804375 * blue) / 0.95047);
        var y = Forward(0.2126729 * red + 0.7151522 * green + 0.0721750 * blue);
        var z = Forward((0.0193339 * red + 0.1191920 * green + 0.9503041 * blue) / 1.08883);
        return string.Format(
            CultureInfo.InvariantCulture,
            "lab({0:F1}, {1:F1}, {2:F1})",
            116d * y - 16d,
            500d * (x - y),
            200d * (y - z));
    }

    private static string ToLch(Color color)
    {
        static double Linearize(byte channel)
        {
            var value = channel / 255d;
            return value <= 0.04045 ? value / 12.92 : Math.Pow((value + 0.055) / 1.055, 2.4);
        }

        static double Forward(double value) =>
            value > 0.008856 ? Math.Cbrt(value) : 7.787 * value + 16d / 116d;

        var red = Linearize(color.R);
        var green = Linearize(color.G);
        var blue = Linearize(color.B);
        var x = Forward((0.4124564 * red + 0.3575761 * green + 0.1804375 * blue) / 0.95047);
        var y = Forward(0.2126729 * red + 0.7151522 * green + 0.0721750 * blue);
        var z = Forward((0.0193339 * red + 0.1191920 * green + 0.9503041 * blue) / 1.08883);
        var lightness = 116d * y - 16d;
        var a = 500d * (x - y);
        var b = 200d * (y - z);
        var chroma = Math.Sqrt(a * a + b * b);
        var hue = chroma < 1e-6 ? 0 : Math.Atan2(b, a) * 180d / Math.PI;
        if (hue < 0)
        {
            hue += 360d;
        }

        return string.Format(
            CultureInfo.InvariantCulture,
            "lch({0:F1} {1:F1} {2})",
            lightness,
            chroma,
            (int)Math.Round(hue, MidpointRounding.AwayFromZero));
    }

    private static string ToXyz(Color color)
    {
        static double Linearize(byte channel)
        {
            var value = channel / 255d;
            return value <= 0.04045 ? value / 12.92 : Math.Pow((value + 0.055) / 1.055, 2.4);
        }

        var red = Linearize(color.R);
        var green = Linearize(color.G);
        var blue = Linearize(color.B);
        return string.Format(
            CultureInfo.InvariantCulture,
            "xyz({0:0.000}, {1:0.000}, {2:0.000})",
            0.4124564 * red + 0.3575761 * green + 0.1804375 * blue,
            0.2126729 * red + 0.7151522 * green + 0.0721750 * blue,
            0.0193339 * red + 0.1191920 * green + 0.9503041 * blue);
    }

    private static string ToYuv(Color color) =>
        string.Format(
            CultureInfo.InvariantCulture,
            "yuv({0}, {1}, {2})",
            (int)Math.Round(0.299 * color.R + 0.587 * color.G + 0.114 * color.B, MidpointRounding.AwayFromZero),
            (int)Math.Round(-0.14713 * color.R - 0.28886 * color.G + 0.436 * color.B, MidpointRounding.AwayFromZero),
            (int)Math.Round(0.615 * color.R - 0.51499 * color.G - 0.10001 * color.B, MidpointRounding.AwayFromZero));

    private static string ToYCbCr(Color color) =>
        string.Format(
            CultureInfo.InvariantCulture,
            "ycbcr({0}, {1}, {2})",
            (int)Math.Round(16d + 0.257 * color.R + 0.504 * color.G + 0.098 * color.B, MidpointRounding.AwayFromZero),
            (int)Math.Round(128d - 0.148 * color.R - 0.291 * color.G + 0.439 * color.B, MidpointRounding.AwayFromZero),
            (int)Math.Round(128d + 0.439 * color.R - 0.368 * color.G - 0.071 * color.B, MidpointRounding.AwayFromZero));
}
