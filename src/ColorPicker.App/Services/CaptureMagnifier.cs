using System.Windows;
using System.Windows.Media;
using ColorPicker.App.Models;

namespace ColorPicker.App.Services;

internal readonly record struct MagnifierSample(
    Int32Rect Crop,
    int MarkerColumn,
    int MarkerRow,
    Color Color);

internal static class CaptureMagnifier
{
    public const int GridSize = 15;

    public static MagnifierSample Create(CapturedMonitor monitor, int localX, int localY)
    {
        var x = Math.Clamp(localX, 0, monitor.Width - 1);
        var y = Math.Clamp(localY, 0, monitor.Height - 1);
        var cropWidth = Math.Min(GridSize, monitor.Width);
        var cropHeight = Math.Min(GridSize, monitor.Height);
        var cropLeft = Math.Clamp(x - GridSize / 2, 0, Math.Max(0, monitor.Width - cropWidth));
        var cropTop = Math.Clamp(y - GridSize / 2, 0, Math.Max(0, monitor.Height - cropHeight));

        return new MagnifierSample(
            new Int32Rect(cropLeft, cropTop, cropWidth, cropHeight),
            x - cropLeft,
            y - cropTop,
            monitor.GetPixel(x, y));
    }
}