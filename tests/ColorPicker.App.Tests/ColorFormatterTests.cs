using System.Windows.Media;
using ColorPicker.App.Models;
using ColorPicker.App.Services;

namespace ColorPicker.App.Tests;

public class ColorFormatterTests
{
    [Fact]
    public void ColorFormatCatalog_DefaultsToHexRgbHsl()
    {
        Assert.Equal(["HEX", "RGB", "HSL"], ColorFormatCatalog.Defaults);
        Assert.Equal(7, ColorFormatCatalog.All.Count);
        Assert.Equal(3, ColorFormatCatalog.RequiredCount);
    }

    [Fact]
    public void NormalizeStored_FallsBackToDefaultsWhenSelectionIsNotThree()
    {
        Assert.Equal(
            ColorFormatCatalog.Defaults,
            ColorFormatCatalog.NormalizeStored(null));
        Assert.Equal(
            ColorFormatCatalog.Defaults,
            ColorFormatCatalog.NormalizeStored(["HEX", "RGB"]));
        Assert.Equal(
            ColorFormatCatalog.Defaults,
            ColorFormatCatalog.NormalizeStored(["HEX", "RGB", "NOPE"]));
        Assert.Equal(
            ColorFormatCatalog.Defaults,
            ColorFormatCatalog.NormalizeStored(["HEX", "hex", "RGB"]));
    }

    [Fact]
    public void NormalizeStored_CanonicalizesAndDeduplicates()
    {
        var formats = ColorFormatCatalog.NormalizeStored(["oklch", "Hex", "cmyk", "rgb"]);

        Assert.Equal(["OKLCH", "HEX", "CMYK"], formats);
    }

    [Fact]
    public void NormalizeSelection_AllowsAnyCountUpToThree()
    {
        Assert.Empty(ColorFormatCatalog.NormalizeSelection([]));
        Assert.Equal(["HSL"], ColorFormatCatalog.NormalizeSelection(["hsl"]));
        Assert.Equal(
            ["HEX", "HSL", "HSB"],
            ColorFormatCatalog.NormalizeSelection(["HEX", "HSL", "HSB", "RGB"]));
    }

    [Fact]
    public void InCatalogOrder_ReturnsFixedCatalogOrder()
    {
        Assert.Equal(
            ["HEX", "RGB", "HSL"],
            ColorFormatCatalog.InCatalogOrder(["HSL", "RGB", "HEX"]));
        Assert.Equal(
            ["HSL", "HWB", "OKLCH"],
            ColorFormatCatalog.InCatalogOrder(["OKLCH", "HSL", "HWB"]));
    }

    [Fact]
    public void NormalizeCustomFormats_TrimsAndFiltersInvalidEntries()
    {
        var formats = ColorFormatCatalog.NormalizeCustomFormats(
            ["  lab  ", "hex", "", "LAB", "lab", "XYZ", "Brand", "ABCDEFGHIJKLMNOPQ"]);

        Assert.Equal(["LAB", "XYZ"], formats);
    }

    [Fact]
    public void NormalizeSelection_AllowsCustomFormats()
    {
        var customFormats = new[] { "LAB", "XYZ" };

        Assert.Equal(
            ["HEX", "LAB", "XYZ"],
            ColorFormatCatalog.NormalizeSelection(["hex", "lab", "XYZ"], customFormats));
        Assert.Equal(
            ["LAB"],
            ColorFormatCatalog.NormalizeSelection(["LAB", "NOPE"], customFormats));
    }

    [Fact]
    public void NormalizeStored_FallsBackWhenCustomFormatIsMissing()
    {
        Assert.Equal(
            ColorFormatCatalog.Defaults,
            ColorFormatCatalog.NormalizeStored(["HEX", "LAB", "XYZ"], ["XYZ"]));
        Assert.Equal(
            ["HEX", "LAB", "XYZ"],
            ColorFormatCatalog.NormalizeStored(["HEX", "LAB", "XYZ"], ["LAB", "XYZ"]));
    }

    [Fact]
    public void InCatalogOrder_PlacesCustomFormatsAfterBuiltIns()
    {
        Assert.Equal(
            ["HEX", "RGB", "LAB"],
            ColorFormatCatalog.InCatalogOrder(["LAB", "RGB", "HEX"], ["LAB"]));
    }

    [Fact]
    public void TryResolveKnownFormat_ValidatesAgainstInternalDictionary()
    {
        Assert.True(ColorFormatCatalog.TryResolveKnownFormat("lab", out var lab));
        Assert.Equal("LAB", lab);
        Assert.True(ColorFormatCatalog.TryResolveKnownFormat(" ycbcr ", out var ycbcr));
        Assert.Equal("YCbCr", ycbcr);
        Assert.False(ColorFormatCatalog.TryResolveKnownFormat("Brand", out _));
        Assert.False(ColorFormatCatalog.TryResolveKnownFormat("", out _));
    }

    [Fact]
    public void Format_FormatsExtendedKnownFormats()
    {
        var color = Color.FromRgb(0x3B, 0x82, 0xF6);

        Assert.Equal("rgba(59, 130, 246, 1)", ColorFormatter.Format(color, "RGBA"));
        Assert.Equal("#3B82F6FF", ColorFormatter.Format(color, "HEXA"));
        Assert.Equal("hsva(217, 76%, 96%, 1)", ColorFormatter.Format(color, "HSVA"));
        Assert.Equal("cmy(77%, 49%, 4%)", ColorFormatter.Format(color, "CMY"));
        Assert.StartsWith("lab(", ColorFormatter.Format(color, "LAB"));
        Assert.StartsWith("lch(", ColorFormatter.Format(color, "LCH"));
        Assert.StartsWith("xyz(", ColorFormatter.Format(color, "XYZ"));
        Assert.StartsWith("yuv(", ColorFormatter.Format(color, "YUV"));
        Assert.StartsWith("ycbcr(", ColorFormatter.Format(color, "YCbCr"));
        Assert.Equal("gray(128%)", ColorFormatter.Format(Color.FromRgb(0x80, 0x80, 0x80), "GRAY"));
        Assert.Equal("#3B82F6", ColorFormatter.Format(color, "ANSI16"));
    }

    [Fact]
    public void ColorFormatter_FormatsAllSupportedFormats()
    {
        var color = Color.FromRgb(0x3B, 0x82, 0xF6);

        Assert.Equal("#3B82F6", ColorFormatter.ToHex(color));
        Assert.Equal("rgb(59, 130, 246)", ColorFormatter.ToRgb(color));
        Assert.Equal("hsl(217, 91%, 60%)", ColorFormatter.ToHsl(color));
        Assert.Equal("hsb(217, 76%, 96%)", ColorFormatter.ToHsb(color));
        Assert.Equal("hwb(217 23% 4%)", ColorFormatter.ToHwb(color));
        Assert.Equal("cmyk(76%, 47%, 0%, 4%)", ColorFormatter.ToCmyk(color));
        Assert.Equal("oklch(0.623 0.188 260)", ColorFormatter.ToOklch(color));
    }

    [Fact]
    public void ColorFormatter_HandlesAchromaticEdgeCases()
    {
        Assert.Equal("hsb(0, 0%, 0%)", ColorFormatter.ToHsb(Colors.Black));
        Assert.Equal("hwb(0 0% 100%)", ColorFormatter.ToHwb(Colors.Black));
        Assert.Equal("cmyk(0%, 0%, 0%, 100%)", ColorFormatter.ToCmyk(Colors.Black));
        Assert.Equal("oklch(0.000 0.000 0)", ColorFormatter.ToOklch(Colors.Black));

        Assert.Equal("hsb(0, 0%, 100%)", ColorFormatter.ToHsb(Colors.White));
        Assert.Equal("hwb(0 100% 0%)", ColorFormatter.ToHwb(Colors.White));
        Assert.Equal("cmyk(0%, 0%, 0%, 0%)", ColorFormatter.ToCmyk(Colors.White));
        Assert.Equal("oklch(1.000 0.000 0)", ColorFormatter.ToOklch(Colors.White));

        var gray = Color.FromRgb(0x80, 0x80, 0x80);
        Assert.Equal("hsb(0, 0%, 50%)", ColorFormatter.ToHsb(gray));
        Assert.Equal("hwb(0 50% 50%)", ColorFormatter.ToHwb(gray));
        Assert.Equal("cmyk(0%, 0%, 0%, 50%)", ColorFormatter.ToCmyk(gray));
        Assert.Equal("oklch(0.600 0.000 0)", ColorFormatter.ToOklch(gray));
    }

    [Fact]
    public void Format_DispatchesByCanonicalFormatName()
    {
        var color = Color.FromRgb(0x3B, 0x82, 0xF6);

        Assert.Equal("#3B82F6", ColorFormatter.Format(color, "HEX"));
        Assert.Equal("rgb(59, 130, 246)", ColorFormatter.Format(color, "RGB"));
        Assert.Equal("hsl(217, 91%, 60%)", ColorFormatter.Format(color, "HSL"));
        Assert.Equal("hsb(217, 76%, 96%)", ColorFormatter.Format(color, "HSB"));
        Assert.Equal("hwb(217 23% 4%)", ColorFormatter.Format(color, "HWB"));
        Assert.Equal("cmyk(76%, 47%, 0%, 4%)", ColorFormatter.Format(color, "CMYK"));
        Assert.Equal("oklch(0.623 0.188 260)", ColorFormatter.Format(color, "OKLCH"));
        Assert.Equal("CopyOklch", ColorFormatter.CopyLabelKey("OKLCH"));
    }
}
