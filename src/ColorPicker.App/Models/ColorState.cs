using System.Windows.Media;
using ColorPicker.App.Services;

namespace ColorPicker.App.Models;

public sealed class ColorState
{
    public const int ShadeCount = 20;
    public const int CenterShadeIndex = 10;
    public const int MaxHistoryCount = 11;

    private const double DarkTargetLightness = 0.18;
    private const double LightTargetLightness = 0.97;
    private const double GamutEpsilon = 0.0001;

    public ColorState()
    {
        Reset();
    }

    public Color CurrentColor { get; private set; }

    public Color BaseColor { get; private set; }

    public IReadOnlyList<Color> ShadeColors { get; private set; } = [];

    public int BaseShadeIndex { get; private set; } = CenterShadeIndex;

    public int SelectedShadeIndex { get; private set; } = CenterShadeIndex;

    public IReadOnlyList<Color> History { get; private set; } = [];

    public void ApplySourceColor(Color color, bool addToHistory = true)
    {
        BaseColor = color;
        ShadeColors = BuildShades(color, out var baseShadeIndex);
        BaseShadeIndex = baseShadeIndex;
        SelectedShadeIndex = baseShadeIndex;
        CurrentColor = color;
        if (addToHistory)
        {
            AddHistory(color);
        }
    }

    public void SelectShade(int index)
    {
        SelectedShadeIndex = Math.Clamp(index, 0, ShadeColors.Count - 1);
        CurrentColor = ShadeColors[SelectedShadeIndex];
    }

    public void AddHistory(Color color)
    {
        var history = History.Where(existing => !SameColor(existing, color)).ToList();
        history.Insert(0, color);
        History = history.Take(MaxHistoryCount).ToList();
    }

    public void ClearHistory() => History = [];

    public void SetHistory(IReadOnlyList<Color> history)
    {
        var normalized = new List<Color>();
        foreach (var color in history)
        {
            if (normalized.Any(existing => SameColor(existing, color)))
            {
                continue;
            }

            normalized.Add(color);
            if (normalized.Count == MaxHistoryCount)
            {
                break;
            }
        }

        History = normalized;
    }

    public void Reset()
    {
        var gray = Color.FromRgb(0x80, 0x80, 0x80);
        BaseColor = gray;
        ShadeColors = BuildShades(gray, out var baseShadeIndex);
        BaseShadeIndex = baseShadeIndex;
        SelectedShadeIndex = baseShadeIndex;
        CurrentColor = gray;
        History = [];
    }

    public static IReadOnlyList<Color> BuildShades(Color baseColor) =>
        BuildShades(baseColor, out _);

    public static IReadOnlyList<Color> BuildShades(Color baseColor, out int baseShadeIndex)
    {
        var baseOklch = ToOklch(baseColor);
        baseShadeIndex = ResolveBaseShadeIndex(baseOklch.Lightness, out var darkTarget, out var lightTarget);
        var shades = new Color[ShadeCount];

        for (var index = 0; index < shades.Length; index++)
        {
            if (index == baseShadeIndex)
            {
                shades[index] = baseColor;
                continue;
            }

            if (index < baseShadeIndex)
            {
                var factor = (baseShadeIndex - index) / (double)baseShadeIndex;
                var lightness = Lerp(baseOklch.Lightness, darkTarget, factor);
                var chroma = baseOklch.Lightness > 1e-6
                    ? baseOklch.Chroma * (lightness / baseOklch.Lightness)
                    : 0;
                shades[index] = FromOklch(lightness, chroma, baseOklch.Hue);
            }
            else
            {
                var factor = (index - baseShadeIndex) / (double)(ShadeCount - 1 - baseShadeIndex);
                var lightness = Lerp(baseOklch.Lightness, lightTarget, factor);
                shades[index] = FromOklch(lightness, baseOklch.Chroma, baseOklch.Hue);
            }
        }

        return shades;
    }

    public static int GetBaseShadeIndex(Color baseColor)
    {
        var baseOklch = ToOklch(baseColor);
        return ResolveBaseShadeIndex(baseOklch.Lightness, out _, out _);
    }

    private static int ResolveBaseShadeIndex(double lightness, out double darkTarget, out double lightTarget)
    {
        darkTarget = Math.Min(DarkTargetLightness, lightness * 0.5);
        lightTarget = Math.Max(LightTargetLightness, lightness);

        var darkRange = Math.Max(0, lightness - darkTarget);
        var lightRange = Math.Max(0, lightTarget - lightness);
        var totalRange = darkRange + lightRange;
        if (totalRange <= GamutEpsilon)
        {
            return CenterShadeIndex;
        }

        var position = darkRange / totalRange * (ShadeCount - 1);
        return Math.Clamp(
            (int)Math.Round(position, MidpointRounding.AwayFromZero),
            0,
            ShadeCount - 1);
    }

    private static Oklch ToOklch(Color color)
    {
        var red = ToLinear(color.R);
        var green = ToLinear(color.G);
        var blue = ToLinear(color.B);

        var l = 0.4122214708 * red + 0.5363325363 * green + 0.0514459929 * blue;
        var m = 0.2119034982 * red + 0.6806995451 * green + 0.1073969566 * blue;
        var s = 0.0883024619 * red + 0.2817188376 * green + 0.6299787005 * blue;

        var lRoot = Math.Cbrt(l);
        var mRoot = Math.Cbrt(m);
        var sRoot = Math.Cbrt(s);

        var lightness = 0.2104542553 * lRoot + 0.7936177850 * mRoot - 0.0040720468 * sRoot;
        var a = 1.9779984951 * lRoot - 2.4285922050 * mRoot + 0.4505937099 * sRoot;
        var b = 0.0259040371 * lRoot + 0.7827717662 * mRoot - 0.8086757660 * sRoot;

        return new Oklch(lightness, Math.Sqrt(a * a + b * b), Math.Atan2(b, a));
    }

    private static Color FromOklch(double lightness, double chroma, double hue)
    {
        var clampedLightness = Math.Clamp(lightness, 0, 1);
        if (clampedLightness <= 0)
        {
            return Colors.Black;
        }

        if (clampedLightness >= 1)
        {
            return Colors.White;
        }

        var mappedChroma = ResolveMaxChroma(clampedLightness, Math.Max(0, chroma), hue);
        var (red, green, blue) = ToLinearRgb(clampedLightness, mappedChroma, hue);
        return Color.FromRgb(ToSrgb(red), ToSrgb(green), ToSrgb(blue));
    }

    private static double ResolveMaxChroma(double lightness, double chroma, double hue)
    {
        if (IsInGamut(ToLinearRgb(lightness, chroma, hue)))
        {
            return chroma;
        }

        var low = 0.0;
        var high = chroma;
        for (var step = 0; step < 24; step++)
        {
            var mid = (low + high) / 2;
            if (IsInGamut(ToLinearRgb(lightness, mid, hue)))
            {
                low = mid;
            }
            else
            {
                high = mid;
            }
        }

        return low;
    }

    private static (double Red, double Green, double Blue) ToLinearRgb(double lightness, double chroma, double hue)
    {
        var a = chroma * Math.Cos(hue);
        var b = chroma * Math.Sin(hue);
        var lRoot = lightness + 0.3963377774 * a + 0.2158037573 * b;
        var mRoot = lightness - 0.1055613458 * a - 0.0638541728 * b;
        var sRoot = lightness - 0.0894841775 * a - 1.2914855480 * b;
        var l = lRoot * lRoot * lRoot;
        var m = mRoot * mRoot * mRoot;
        var s = sRoot * sRoot * sRoot;

        return (
            4.0767416621 * l - 3.3077115913 * m + 0.2309699292 * s,
            -1.2684380046 * l + 2.6097574011 * m - 0.3413193965 * s,
            -0.0041960863 * l - 0.7034186147 * m + 1.7076147010 * s);
    }

    private static bool IsInGamut((double Red, double Green, double Blue) color) =>
        color.Red >= -GamutEpsilon && color.Red <= 1 + GamutEpsilon &&
        color.Green >= -GamutEpsilon && color.Green <= 1 + GamutEpsilon &&
        color.Blue >= -GamutEpsilon && color.Blue <= 1 + GamutEpsilon;

    private static double ToLinear(byte channel)
    {
        var value = channel / 255d;
        return value <= 0.04045
            ? value / 12.92
            : Math.Pow((value + 0.055) / 1.055, 2.4);
    }

    private static byte ToSrgb(double linear)
    {
        var clamped = Math.Clamp(linear, 0, 1);
        var encoded = clamped <= 0.0031308
            ? 12.92 * clamped
            : 1.055 * Math.Pow(clamped, 1 / 2.4) - 0.055;
        return (byte)Math.Clamp((int)Math.Round(encoded * 255, MidpointRounding.AwayFromZero), 0, 255);
    }

    private static double Lerp(double start, double end, double factor) => start + (end - start) * factor;

    private static bool SameColor(Color first, Color second) =>
        first.R == second.R && first.G == second.G && first.B == second.B;

    private readonly record struct Oklch(double Lightness, double Chroma, double Hue);
}