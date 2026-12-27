using System.Windows.Media;
using ColorPicker.App.Models;
using ColorPicker.App.Services;

namespace ColorPicker.App.Tests;

public class ColorStateTests
{
    [Fact]
    public void ColorParser_AcceptsSupportedFormats()
    {
        Assert.True(ColorParser.TryParse("#fff", out var shortHex));
        Assert.Equal(Colors.White, shortHex);
        Assert.True(ColorParser.TryParse("1A2B3C", out var plainHex));
        Assert.Equal(Color.FromRgb(0x1A, 0x2B, 0x3C), plainHex);
        Assert.True(ColorParser.TryParse("rgb(255, 0, 128)", out var rgb));
        Assert.Equal(Color.FromRgb(255, 0, 128), rgb);
        Assert.True(ColorParser.TryParse("hsl(0, 100%, 50%)", out var hsl));
        Assert.Equal(Colors.Red, hsl);
        Assert.False(ColorParser.TryParse("not-a-color", out _));
    }

    [Fact]
    public void ColorFormatter_UsesStableUppercaseAndHslFormats()
    {
        var color = Color.FromRgb(0xE5, 0x39, 0x35);
        Assert.Equal("#E53935", ColorFormatter.ToHex(color));
        Assert.Equal("rgb(229, 57, 53)", ColorFormatter.ToRgb(color));
        Assert.Equal("hsl(1, 77%, 55%)", ColorFormatter.ToHsl(color));
    }

    [Fact]
    public void ColorState_SelectShade_DoesNotRebuildShadesOrHistory()
    {
        var state = new ColorState();
        var shadesBefore = state.ShadeColors;
        var historyBefore = state.History;

        state.SelectShade(4);

        Assert.Equal(4, state.SelectedShadeIndex);
        Assert.Equal(shadesBefore[4], state.CurrentColor);
        Assert.Same(shadesBefore, state.ShadeColors);
        Assert.Same(historyBefore, state.History);
        Assert.Equal(Color.FromRgb(0x80, 0x80, 0x80), state.BaseColor);
    }

    [Fact]
    public void ColorState_ApplySourceColor_RebuildsShadesAndMovesHistory()
    {
        var state = new ColorState();
        var source = Color.FromRgb(0xE5, 0x39, 0x35);

        state.ApplySourceColor(source);

        Assert.Equal(source, state.CurrentColor);
        Assert.Equal(source, state.BaseColor);
        Assert.Equal(source, state.ShadeColors[state.BaseShadeIndex]);
        Assert.Equal(state.BaseShadeIndex, state.SelectedShadeIndex);
        Assert.Single(state.History);
        Assert.Equal(source, state.History[0]);
    }

    [Fact]
    public void ColorState_BuildShades_UsesPerceptuallyEvenOklchSteps()
    {
        var baseColor = Color.FromRgb(0x23, 0xA6, 0xD6);
        var shades = ColorState.BuildShades(baseColor, out var baseIndex);

        Assert.Equal(ColorState.ShadeCount, shades.Count);
        Assert.Equal(baseColor, shades[baseIndex]);

        var lightness = shades.Select(ToOklabLightness).ToArray();
        for (var index = 0; index < shades.Count - 1; index++)
        {
            Assert.True(lightness[index] < lightness[index + 1]);
        }

        Assert.InRange(lightness[0], 0.17, 0.19);
        Assert.True(StepsAreEven(lightness.Take(baseIndex + 1).ToArray()));
        Assert.True(StepsAreEven(lightness.Skip(baseIndex).ToArray()));

        var grayShades = ColorState.BuildShades(Color.FromRgb(0x80, 0x80, 0x80));
        Assert.All(grayShades, shade => Assert.True(shade.R == shade.G && shade.G == shade.B));
    }

    [Fact]
    public void ColorState_BuildShades_MovesBaseIndexForExtremeColors()
    {
        var dark = Color.FromRgb(0x10, 0x10, 0x10);
        var light = Color.FromRgb(0xF5, 0xF5, 0xF5);

        var darkShades = ColorState.BuildShades(dark, out var darkIndex);
        var lightShades = ColorState.BuildShades(light, out var lightIndex);

        Assert.True(darkIndex < ColorState.CenterShadeIndex);
        Assert.True(lightIndex > ColorState.CenterShadeIndex);
        Assert.Equal(dark, darkShades[darkIndex]);
        Assert.Equal(light, lightShades[lightIndex]);

        for (var index = 0; index < darkShades.Count - 1; index++)
        {
            Assert.NotEqual(darkShades[index], darkShades[index + 1]);
            Assert.NotEqual(lightShades[index], lightShades[index + 1]);
        }
    }

    [Fact]
    public void ResolvePreviewSelectionColor_IsVisibleAndKeepsTextReadable()
    {
        var samples = new[]
        {
            Color.FromRgb(0x04, 0x15, 0x1B),
            Color.FromRgb(0x80, 0x80, 0x80),
            Color.FromRgb(0x21, 0xB8, 0xAD),
            Color.FromRgb(0xF8, 0xF8, 0xF8)
        };

        foreach (var background in samples)
        {
            var selection = ColorBackgroundService.ResolvePreviewSelectionColor(background);
            var alpha = selection.A / 255d;
            var blended = Color.FromRgb(
                (byte)Math.Round(background.R * (1 - alpha) + selection.R * alpha),
                (byte)Math.Round(background.G * (1 - alpha) + selection.G * alpha),
                (byte)Math.Round(background.B * (1 - alpha) + selection.B * alpha));
            var textColor = ColorBackgroundService.ResolvePreviewTextColor(background);
            var difference = Math.Abs(blended.R - background.R) +
                             Math.Abs(blended.G - background.G) +
                             Math.Abs(blended.B - background.B);

            Assert.True(difference >= 24, $"Selection is not visible for {background}: diff={difference}.");
            Assert.True(ColorBackgroundService.ContrastRatio(textColor, blended) >= 4.5);
        }
    }
    [Fact]
    public void ResolvePreviewCaretColor_IsHighContrastForMidGrayAndEdges()
    {
        var samples = new[]
        {
            Color.FromRgb(0x00, 0x00, 0x00),
            Color.FromRgb(0x80, 0x80, 0x80),
            Color.FromRgb(0xF4, 0xC4, 0x7A),
            Color.FromRgb(0xFF, 0xFF, 0xFF)
        };

        foreach (var background in samples)
        {
            var caret = ColorBackgroundService.ResolvePreviewCaretColor(background);
            Assert.NotEqual(background, caret);
            Assert.True(
                ColorBackgroundService.ContrastRatio(caret, background) >= 4.5,
                $"Caret contrast is too low for {background}: {caret}.");
        }
    }

    [Fact]
    public void ResolvePreviewActionBackgroundColor_UsesNeutralDarkForLightCurrentColor()
    {
        Assert.Equal(
            Color.FromRgb(0x25, 0x25, 0x25),
            ColorBackgroundService.ResolvePreviewActionBackgroundColor(Colors.White));
        Assert.Equal(
            Color.FromRgb(0x25, 0x25, 0x25),
            ColorBackgroundService.ResolvePreviewActionBackgroundColor(Color.FromRgb(0xF4, 0xC4, 0x7A)));
        Assert.Equal(
            Colors.White,
            ColorBackgroundService.ResolvePreviewActionBackgroundColor(Color.FromRgb(0x10, 0x10, 0x10)));
    }

    [Fact]
    public void ResolvePreviewBorderColor_UsesShadeBaseColorAndStaysVisible()
    {
        var baseColor = Color.FromRgb(0x21, 0xB8, 0xAD);
        var darkShade = ColorState.BuildShades(baseColor)[4];

        Assert.Equal(
            baseColor,
            ColorBackgroundService.ResolvePreviewBorderColor(darkShade, baseColor));

        var centeredBorder = ColorBackgroundService.ResolvePreviewBorderColor(baseColor, baseColor);
        Assert.NotEqual(baseColor, centeredBorder);
        Assert.True(ColorBackgroundService.ContrastRatio(centeredBorder, baseColor) >= 1.25);
        Assert.True(centeredBorder.G > centeredBorder.R);
        Assert.True(centeredBorder.B > centeredBorder.R);
    }
    [Fact]
    public void CreatePageBackgroundBrush_LightTheme_KeepsColorVisibilityNearShadeEdges()
    {
        var shades = ColorState.BuildShades(Color.FromRgb(0x21, 0xB8, 0xAD));

        foreach (var index in new[] { 5, ColorState.ShadeCount - 5 })
        {
            var brush = ColorBackgroundService.CreatePageBackgroundBrush(shades[index], isDarkTheme: false);
            var start = brush.GradientStops[0].Color;
            var chroma = Math.Max(start.R, Math.Max(start.G, start.B)) -
                         Math.Min(start.R, Math.Min(start.G, start.B));

            Assert.True(chroma >= 20, $"Shade {index} should keep visible theme color, chroma was {chroma}.");
            Assert.NotEqual(Color.FromRgb(0xF8, 0xF8, 0xF8), start);
        }
    }
    [Fact]
    public void BackgroundSource_AlwaysUsesBaseColorRegardlessOfSelectedShade()
    {
        var baseColor = Color.FromRgb(0x31, 0xC4, 0x8D);
        var shades = ColorState.BuildShades(baseColor);

        for (var index = 0; index < shades.Count; index++)
        {
            Assert.Equal(baseColor, ColorBackgroundService.ResolveBackgroundSourceColor(baseColor, shades[index]));
        }

        var darkLow = ColorBackgroundService.CreatePageBackgroundBrush(
            ColorBackgroundService.ResolveBackgroundSourceColor(baseColor, shades[0]),
            isDarkTheme: true);
        var darkHigh = ColorBackgroundService.CreatePageBackgroundBrush(
            ColorBackgroundService.ResolveBackgroundSourceColor(baseColor, shades[ColorState.ShadeCount - 1]),
            isDarkTheme: true);
        Assert.Equal(darkLow.GradientStops[0].Color, darkHigh.GradientStops[0].Color);
        Assert.Equal(Color.FromRgb(0x30, 0x30, 0x30), darkLow.GradientStops[1].Color);
        Assert.Equal(Color.FromRgb(0x30, 0x30, 0x30), darkHigh.GradientStops[1].Color);

        var lightLow = ColorBackgroundService.CreatePageBackgroundBrush(
            ColorBackgroundService.ResolveBackgroundSourceColor(baseColor, shades[0]),
            isDarkTheme: false);
        var lightHigh = ColorBackgroundService.CreatePageBackgroundBrush(
            ColorBackgroundService.ResolveBackgroundSourceColor(baseColor, shades[ColorState.ShadeCount - 1]),
            isDarkTheme: false);
        Assert.Equal(lightLow.GradientStops[0].Color, lightHigh.GradientStops[0].Color);
        Assert.Equal(Color.FromRgb(0xF8, 0xF8, 0xF8), lightLow.GradientStops[1].Color);
    }

    [Fact]
    public void LightBackground_FromBaseColor_StartsLighterAndKeepsColor()
    {
        var baseColor = Color.FromRgb(0x21, 0xB8, 0xAD);
        var brush = ColorBackgroundService.CreatePageBackgroundBrush(baseColor, isDarkTheme: false);
        var start = brush.GradientStops[0].Color;
        var chroma = Math.Max(start.R, Math.Max(start.G, start.B)) -
                     Math.Min(start.R, Math.Min(start.G, start.B));

        Assert.True(chroma >= 10, $"Light start should keep color, chroma was {chroma}.");
        Assert.Equal(Color.FromRgb(0xB3, 0xE4, 0xE0), start);
        Assert.Equal(Color.FromRgb(0xF8, 0xF8, 0xF8), brush.GradientStops[1].Color);
    }
    [Fact]
    public void ResolveFormatsCardColor_UsesFixedTranslucentCardColorsPerTheme()
    {
        var selected = Color.FromRgb(0x21, 0xB8, 0xAD);
        var lightCard = Color.FromArgb(0x80, 0xFF, 0xFF, 0xFF);
        var darkCard = Color.FromArgb(0x80, 0x20, 0x20, 0x20);

        Assert.Equal(
            lightCard,
            ColorBackgroundService.ResolveFormatsCardColor(selected, isDarkTheme: false));
        Assert.Equal(
            darkCard,
            ColorBackgroundService.ResolveFormatsCardColor(selected, isDarkTheme: true));
        Assert.Equal(
            darkCard,
            ColorBackgroundService.ResolveFormatsCardColor(Colors.White, isDarkTheme: true));
        Assert.Equal(
            darkCard,
            ColorBackgroundService.ResolveFormatsCardColor(Colors.Black, isDarkTheme: true));
    }

    private static bool StepsAreEven(double[] lightness)
    {
        var steps = new double[lightness.Length - 1];
        for (var index = 0; index < steps.Length; index++)
        {
            steps[index] = lightness[index + 1] - lightness[index];
        }

        return steps.Max() - steps.Min() < 0.01;
    }

    private static double ToOklabLightness(Color color)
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
        return 0.2104542553 * l + 0.7936177850 * m - 0.0040720468 * s;
    }
}
