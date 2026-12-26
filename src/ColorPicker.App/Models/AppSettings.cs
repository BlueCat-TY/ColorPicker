using System.Windows.Media;

namespace ColorPicker.App.Models;

public sealed record AppSettings(
    AppTheme Theme,
    IReadOnlyList<Color> History,
    bool MinimizeToTray = false,
    string Language = "zh-CN")
{
    public static AppSettings Default => new(AppTheme.System, [], false);
}
