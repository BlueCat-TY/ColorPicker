using System.Windows.Media;

namespace ColorPicker.App.Models;

public sealed record AppSettings(
    AppTheme Theme,
    IReadOnlyList<Color> History,
    bool MinimizeToTray = false,
    string Language = "zh-CN")
{
    public IReadOnlyList<string> HomeColorFormats { get; init; } = ColorFormatCatalog.Defaults;

    public IReadOnlyList<string> CustomColorFormats { get; init; } = [];

    public static AppSettings Default => new(AppTheme.System, [], false);
}
