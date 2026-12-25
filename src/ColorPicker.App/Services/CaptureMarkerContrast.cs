using System.Windows.Media;

namespace ColorPicker.App.Services;

internal static class CaptureMarkerContrast
{
    private static readonly Color Black = Color.FromRgb(0x00, 0x00, 0x00);
    private static readonly Color White = Color.FromRgb(0xFF, 0xFF, 0xFF);

    public static bool UseLightMarker(Color sampleColor) =>
        ColorBackgroundService.ContrastRatio(White, sampleColor) >=
        ColorBackgroundService.ContrastRatio(Black, sampleColor);
}