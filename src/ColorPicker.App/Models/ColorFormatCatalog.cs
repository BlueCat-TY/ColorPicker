namespace ColorPicker.App.Models;

public static class ColorFormatCatalog
{
    public const int RequiredCount = 3;
    public const int MaxCustomFormatLength = 16;

    public static IReadOnlyList<string> All { get; } =
        ["HEX", "RGB", "HSL", "HSB", "HWB", "CMYK", "OKLCH"];

    public static IReadOnlyList<string> Extended { get; } =
        ["HSVA", "RGBA", "HEXA", "HSLA", "LAB", "LCH", "XYZ", "YUV", "YCbCr", "CMY", "HSV", "GRAY", "ANSI16", "ANSI256"];

    public static IReadOnlyList<string> Defaults { get; } =
        ["HEX", "RGB", "HSL"];

    private static readonly IReadOnlyDictionary<string, string> KnownFormats =
        All.Concat(Extended)
            .ToDictionary(format => format, format => format, StringComparer.OrdinalIgnoreCase);

    public static bool IsBuiltIn(string value) =>
        All.Any(format => string.Equals(format, value, StringComparison.OrdinalIgnoreCase));

    public static bool TryResolveKnownFormat(string? value, out string canonical)
    {
        canonical = string.Empty;
        if (string.IsNullOrWhiteSpace(value))
        {
            return false;
        }

        if (KnownFormats.TryGetValue(value.Trim(), out var resolved))
        {
            canonical = resolved;
            return true;
        }

        return false;
    }

    public static IReadOnlyList<string> NormalizeCustomFormats(IEnumerable<string?>? values)
    {
        if (values is null)
        {
            return [];
        }

        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var result = new List<string>();
        foreach (var value in values)
        {
            if (!TryResolveKnownFormat(value, out var canonical) ||
                IsBuiltIn(canonical) ||
                !seen.Add(canonical))
            {
                continue;
            }

            result.Add(canonical);
        }

        return result;
    }

    public static IReadOnlyList<string> NormalizeStored(
        IEnumerable<string?>? values,
        IEnumerable<string>? customFormats = null)
    {
        var normalized = NormalizeSelection(values, customFormats);
        return normalized.Count == RequiredCount ? normalized : Defaults;
    }

    public static IReadOnlyList<string> NormalizeSelection(
        IEnumerable<string?>? values,
        IEnumerable<string>? customFormats = null)
    {
        if (values is null)
        {
            return [];
        }

        var customs = NormalizeCustomFormats(customFormats);
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var result = new List<string>();
        foreach (var value in values)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                continue;
            }

            if (!TryResolveKnownFormat(value, out var canonical) ||
                (!IsBuiltIn(canonical) &&
                 !customs.Contains(canonical, StringComparer.OrdinalIgnoreCase)) ||
                !seen.Add(canonical))
            {
                continue;
            }

            result.Add(canonical);
            if (result.Count == RequiredCount)
            {
                break;
            }
        }

        return result;
    }

    public static IReadOnlyList<string> InCatalogOrder(
        IEnumerable<string> selected,
        IEnumerable<string>? customFormats = null)
    {
        var set = new HashSet<string>(selected, StringComparer.OrdinalIgnoreCase);
        var customs = NormalizeCustomFormats(customFormats);
        return All.Where(set.Contains).Concat(customs.Where(set.Contains)).ToArray();
    }
}
