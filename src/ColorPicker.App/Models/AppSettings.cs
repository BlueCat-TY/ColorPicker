using System.Windows.Media;

namespace ColorPicker.App.Models;

public sealed record AppSettings(
    AppTheme Theme,
    IReadOnlyList<Color> History,
    bool MinimizeToTray = false,
    string Language = "zh-CN",
    bool SilentStartup = false)
{
    public IReadOnlyList<string> HomeColorFormats { get; init; } = ColorFormatCatalog.Defaults;

    public IReadOnlyList<string> CustomColorFormats { get; init; } = [];

    public string AccentColor { get; init; } = AccentColorCatalog.DefaultId;

    public static AppSettings Default => new(AppTheme.System, [], false, "zh-CN", false);
}
