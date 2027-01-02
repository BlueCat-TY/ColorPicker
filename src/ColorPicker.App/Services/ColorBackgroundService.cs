using System.Windows;
using System.Windows.Media;
using ColorPicker.App.Models;

namespace ColorPicker.App.Services;

public static class ColorBackgroundService
{
    private const double MinAccentContrast = 4.5;
    private const double MinPreviewBorderContrast = 1.25;
    private const double MaxPreviewBorderBlend = 0.5;

    private const double LightStartColorWeight = 0.32;
    private const double DarkStartColorWeight = 0.36;

    private const byte LightEndValue = 0xF8;
    private const byte LightStartCeiling = 0xF4;
    private const byte DarkEndValue = 0x30;
    private const byte FormatsCardOpacity = 0x80;

    private static Color _currentColor = Color.FromRgb(0x80, 0x80, 0x80);
    private static Color _baseColor = Color.FromRgb(0x80, 0x80, 0x80);
    private static Color _surfaceBaseColor = Color.FromRgb(0xFC, 0xFD, 0xFC);
    private static Color _fallbackAccentColor = Color.FromRgb(0x24, 0x74, 0x45);
    private static bool _isDarkTheme;

    public static Color CurrentColor => _currentColor;

    public static bool IsDarkTheme => _isDarkTheme;

    public static void SetCurrentColor(Color color) => SetColors(color, color);

    public static void SetColors(Color baseColor, Color currentColor)
    {
        _baseColor = baseColor;
        _currentColor = currentColor;
        ReplaceActiveThemeResources();
    }

    internal static void Refresh(ResourceDictionary themeResources)
    {
        if (themeResources["SurfaceBrush"] is SolidColorBrush surfaceBrush)
        {
            _surfaceBaseColor = surfaceBrush.Color;
        }

        if (themeResources["AccentBrush"] is SolidColorBrush accentBrush)
        {
            _fallbackAccentColor = accentBrush.Color;
        }

        _isDarkTheme = IsDarkThemeDictionary(themeResources);
        ApplyToDictionary(themeResources);
    }

    private static void ApplyToDictionary(ResourceDictionary themeResources)
    {
        var backgroundSourceColor = ResolveBackgroundSourceColor(_baseColor, _currentColor);
        var pageBackground = CreatePageBackgroundBrush(backgroundSourceColor, _isDarkTheme);

        themeResources["CardBackgroundBrush"] = pageBackground;
        themeResources["PageBackgroundBrush"] = pageBackground;

        var accent = ResolveAccentColor(_currentColor, _surfaceBaseColor, _fallbackAccentColor);
        var accentBrush = new SolidColorBrush(accent);
        accentBrush.Freeze();
        themeResources["CurrentColorAccentBrush"] = accentBrush;

        var accentTintBrush = new SolidColorBrush(Color.FromArgb(0x2E, accent.R, accent.G, accent.B));
        accentTintBrush.Freeze();
        themeResources["CurrentColorAccentTintBrush"] = accentTintBrush;

        var previewTextBrush = new SolidColorBrush(ResolvePreviewTextColor(_currentColor));
        previewTextBrush.Freeze();
        themeResources["PreviewTextBrush"] = previewTextBrush;
        var previewCaretBrush = new SolidColorBrush(ResolvePreviewCaretColor(_currentColor));
        previewCaretBrush.Freeze();
        themeResources["PreviewCaretBrush"] = previewCaretBrush;

        var previewSelectionBrush = new SolidColorBrush(ResolvePreviewSelectionColor(_currentColor));
        previewSelectionBrush.Freeze();
        themeResources["PreviewSelectionBrush"] = previewSelectionBrush;

        var previewBorderBrush = new SolidColorBrush(ResolvePreviewBorderColor(_currentColor, _baseColor));
        previewBorderBrush.Freeze();
        themeResources["PreviewBorderBrush"] = previewBorderBrush;

        var lightPreviewText = ContrastRatio(Color.FromRgb(0xFF, 0xFF, 0xFF), _currentColor) >= MinAccentContrast;
        themeResources["PreviewActionBackgroundBrush"] = CreateFrozenBrush(
            ResolvePreviewActionBackgroundColor(_currentColor));
        themeResources["PreviewActionForegroundBrush"] = CreateFrozenBrush(
            lightPreviewText ? Color.FromRgb(0x1E, 0x29, 0x23) : Color.FromRgb(0xFF, 0xFF, 0xFF));
        themeResources["PreviewActionHoverBorderBrush"] = CreateFrozenBrush(
            lightPreviewText ? Color.FromArgb(0x99, 0xFF, 0xFF, 0xFF) : Color.FromArgb(0x99, 0x1E, 0x29, 0x23));
        themeResources["PreviewActionKbdBrush"] = CreateFrozenBrush(
            lightPreviewText ? Color.FromArgb(0x12, 0x00, 0x00, 0x00) : Color.FromArgb(0x2E, 0xFF, 0xFF, 0xFF));
        themeResources["PreviewDecorRingBrush"] = CreateFrozenBrush(
            lightPreviewText ? Color.FromArgb(0x2B, 0xFF, 0xFF, 0xFF) : Color.FromArgb(0x17, 0x1E, 0x29, 0x23));

        var formatsCardColor = ResolveFormatsCardColor(_currentColor, _isDarkTheme);
        ThemeService.ApplyAccentOverrides(themeResources, _isDarkTheme);

        var formatsCardBrush = new SolidColorBrush(formatsCardColor);
        formatsCardBrush.Freeze();
        themeResources["FormatsCardBrush"] = formatsCardBrush;


    }

    internal static Color ResolveFormatsCardColor(Color currentColor, bool isDarkTheme)
    {
        if (!isDarkTheme)
        {
            return Color.FromArgb(FormatsCardOpacity, 0xFF, 0xFF, 0xFF);
        }

        return Color.FromArgb(FormatsCardOpacity, 0x20, 0x20, 0x20);
    }

    internal static Color ResolveBackgroundSourceColor(Color baseColor, Color currentColor) => baseColor;

    internal static LinearGradientBrush CreatePageBackgroundBrush(Color currentColor, bool isDarkTheme)
    {
        var brush = new LinearGradientBrush
        {
            MappingMode = BrushMappingMode.RelativeToBoundingBox
        };

        if (isDarkTheme)
        {
            brush.StartPoint = new Point(0, 0);
            brush.EndPoint = new Point(1, 1);
            brush.GradientStops.Add(new GradientStop(Mix(Color.FromRgb(0x00, 0x00, 0x00), currentColor, DarkStartColorWeight), 0));
            brush.GradientStops.Add(new GradientStop(Color.FromRgb(DarkEndValue, DarkEndValue, DarkEndValue), 1));
        }
        else
        {
            brush.StartPoint = new Point(0, 0);
            brush.EndPoint = new Point(1, 1);
            var endColor = Color.FromRgb(LightEndValue, LightEndValue, LightEndValue);
            brush.GradientStops.Add(new GradientStop(ClampRange(Mix(endColor, currentColor, LightStartColorWeight), 0, LightStartCeiling), 0));
            brush.GradientStops.Add(new GradientStop(Color.FromRgb(LightEndValue, LightEndValue, LightEndValue), 1));
        }

        brush.Freeze();
        return brush;
    }

    internal static Color ResolvePreviewTextColor(Color currentColor) =>
        ContrastRatio(Color.FromRgb(0xFF, 0xFF, 0xFF), currentColor) >= MinAccentContrast
            ? Color.FromRgb(0xFF, 0xFF, 0xFF)
            : Color.FromRgb(0x1E, 0x29, 0x23);

    internal static Color ResolvePreviewActionBackgroundColor(Color currentColor) =>
        ContrastRatio(Color.FromRgb(0xFF, 0xFF, 0xFF), currentColor) >= MinAccentContrast
            ? Color.FromRgb(0xFF, 0xFF, 0xFF)
            : Color.FromRgb(0x25, 0x25, 0x25);
    internal static Color ResolvePreviewCaretColor(Color currentColor) =>
        ContrastRatio(Color.FromRgb(0xFF, 0xFF, 0xFF), currentColor) >= MinAccentContrast
            ? Color.FromRgb(0xFF, 0xFF, 0xFF)
            : Color.FromRgb(0x00, 0x00, 0x00);

    internal static Color ResolvePreviewSelectionColor(Color currentColor)
    {
        var luminance = RelativeLuminance(currentColor);
        if (luminance < 0.05)
        {
            return Color.FromArgb(0x40, 0xFF, 0xFF, 0xFF);
        }

        if (luminance > 0.45)
        {
            return Color.FromArgb(0x4D, 0x1E, 0x29, 0x23);
        }

        var textColor = ResolvePreviewTextColor(currentColor);
        return textColor.R == 0xFF
            ? Color.FromArgb(0x59, 0x00, 0x00, 0x00)
            : Color.FromArgb(0x59, 0xFF, 0xFF, 0xFF);
    }
    internal static Color ResolvePreviewBorderColor(Color currentColor, Color baseColor)
    {
        var border = baseColor;
        if (ContrastRatio(border, currentColor) >= MinPreviewBorderContrast)
        {
            return Color.FromRgb(border.R, border.G, border.B);
        }

        var target = RelativeLuminance(currentColor) > 0.179
            ? Color.FromRgb(0x00, 0x00, 0x00)
            : Color.FromRgb(0xFF, 0xFF, 0xFF);

        var low = 0.0;
        var high = MaxPreviewBorderBlend;
        for (var step = 0; step < 24; step++)
        {
            var mid = (low + high) / 2;
            var candidate = Mix(border, target, mid);
            if (ContrastRatio(candidate, currentColor) >= MinPreviewBorderContrast)
            {
                high = mid;
            }
            else
            {
                low = mid;
            }
        }

        var adjusted = Mix(border, target, Math.Min(MaxPreviewBorderBlend, high + 0.002));
        return Color.FromRgb(adjusted.R, adjusted.G, adjusted.B);
    }
    private static void ReplaceActiveThemeResources()
    {
        var dictionaries = Application.Current?.Resources.MergedDictionaries;
        if (dictionaries is null)
        {
            return;
        }

        for (var index = 0; index < dictionaries.Count; index++)
        {
            if (!IsThemeDictionary(dictionaries[index]))
            {
                continue;
            }

            var source = dictionaries[index].Source;
            var replacement = new ResourceDictionary
            {
                Source = new Uri(source!.OriginalString, UriKind.RelativeOrAbsolute)
            };
            ApplyToDictionary(replacement);
            dictionaries[index] = replacement;
        }
    }

    private static bool IsThemeDictionary(ResourceDictionary dictionary)
    {
        var source = dictionary.Source?.OriginalString;
        return source is not null &&
               (source.EndsWith("Themes/Light.xaml", StringComparison.OrdinalIgnoreCase) ||
                source.EndsWith("Themes/Dark.xaml", StringComparison.OrdinalIgnoreCase));
    }

    private static bool IsDarkThemeDictionary(ResourceDictionary dictionary)
    {
        var source = dictionary.Source?.OriginalString;
        return source is not null && source.EndsWith("Themes/Dark.xaml", StringComparison.OrdinalIgnoreCase);
    }

    internal static Color ResolveAccentColor(Color currentColor, Color backgroundColor, Color fallbackAccent)
    {
        if (IsPureBlackOrWhite(currentColor))
        {
            return fallbackAccent;
        }

        if (ContrastRatio(currentColor, backgroundColor) >= MinAccentContrast)
        {
            return currentColor;
        }

        var target = RelativeLuminance(backgroundColor) > 0.179
            ? Color.FromRgb(0x00, 0x00, 0x00)
            : Color.FromRgb(0xFF, 0xFF, 0xFF);

        if (ContrastRatio(target, backgroundColor) < MinAccentContrast)
        {
            return fallbackAccent;
        }

        var low = 0.0;
        var high = 1.0;
        for (var step = 0; step < 24; step++)
        {
            var mid = (low + high) / 2;
            var candidate = Mix(currentColor, target, mid);
            if (ContrastRatio(candidate, backgroundColor) >= MinAccentContrast)
            {
                high = mid;
            }
            else
            {
                low = mid;
            }
        }

        return Mix(currentColor, target, Math.Min(1.0, high + 0.002));
    }

    internal static double ContrastRatio(Color first, Color second)
    {
        var firstLuminance = RelativeLuminance(first);
        var secondLuminance = RelativeLuminance(second);
        var lighter = Math.Max(firstLuminance, secondLuminance);
        var darker = Math.Min(firstLuminance, secondLuminance);
        return (lighter + 0.05) / (darker + 0.05);
    }

    private static bool IsPureBlackOrWhite(Color color) =>
        (color.R == 0 && color.G == 0 && color.B == 0) ||
        (color.R == 255 && color.G == 255 && color.B == 255);

    private static double RelativeLuminance(Color color) =>
        0.2126 * Linearize(color.R) + 0.7152 * Linearize(color.G) + 0.0722 * Linearize(color.B);

    private static double Linearize(byte channel)
    {
        var value = channel / 255.0;
        return value <= 0.04045
            ? value / 12.92
            : Math.Pow((value + 0.055) / 1.055, 2.4);
    }

    private static Color ClampRange(Color color, byte floor, byte ceiling) =>
        Color.FromRgb(
            Math.Clamp(color.R, floor, ceiling),
            Math.Clamp(color.G, floor, ceiling),
            Math.Clamp(color.B, floor, ceiling));

    private static SolidColorBrush CreateFrozenBrush(Color color)
    {
        var brush = new SolidColorBrush(color);
        brush.Freeze();
        return brush;
    }

    private static Color Mix(Color baseColor, Color currentColor, double alpha)
    {
        return Color.FromRgb(
            MixChannel(baseColor.R, currentColor.R, alpha),
            MixChannel(baseColor.G, currentColor.G, alpha),
            MixChannel(baseColor.B, currentColor.B, alpha));
    }

    private static byte MixChannel(byte baseChannel, byte currentChannel, double alpha)
    {
        var value = baseChannel * (1 - alpha) + currentChannel * alpha;
        return (byte)Math.Clamp((int)Math.Round(value), 0, 255);
    }
}

