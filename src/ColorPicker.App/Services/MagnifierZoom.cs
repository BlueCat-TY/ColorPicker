namespace ColorPicker.App.Services;

internal static class MagnifierZoom
{
    public const double Minimum = 1d;
    public const double Default = 1;
    public const double Maximum = 3;
    public const double Step = 0.25;
    public const double BasePreviewSize = 130;
    public const double HorizontalChrome = 16;
    public const double VerticalChrome = 79;
    public const double HintGap = 8;
    public const double StackedHintExtra = 15;
    public const double PanelHorizontalInset = 18;

    public static double Adjust(double currentZoom, int wheelDelta)
    {
        var current = double.IsFinite(currentZoom) ? Clamp(currentZoom) : Default;
        if (wheelDelta == 0)
        {
            return current;
        }

        var direction = wheelDelta > 0 ? 1d : -1d;
        return Clamp(current + direction * Step);
    }

    public static double Clamp(double zoom) => Math.Clamp(zoom, Minimum, Maximum);

    public static double ResolvePreviewSize(double zoom) => BasePreviewSize * Clamp(zoom);

    public static double ResolvePanelWidth(double zoom) => ResolvePreviewSize(zoom) + HorizontalChrome;

    public static double ResolvePanelHeight(double zoom) => ResolvePreviewSize(zoom) + VerticalChrome;

    public static double ResolvePanelHeight(double zoom, bool stackedHints) =>
        ResolvePreviewSize(zoom) + VerticalChrome + (stackedHints ? StackedHintExtra : 0);

    public static bool CanShareHintLine(double panelWidth, double firstHintWidth, double secondHintWidth) =>
        firstHintWidth + HintGap + secondHintWidth <= Math.Max(0, panelWidth - PanelHorizontalInset);
}
