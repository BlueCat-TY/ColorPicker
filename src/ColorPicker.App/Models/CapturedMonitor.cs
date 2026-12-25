using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace ColorPicker.App.Models;

internal sealed class CapturedMonitor
{
    public CapturedMonitor(
        Int32Rect bounds,
        double dpiScale,
        BitmapSource image,
        byte[] pixels,
        int stride)
    {
        if (bounds.Width <= 0 || bounds.Height <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(bounds));
        }

        if (stride < bounds.Width * 4 || pixels.Length < stride * bounds.Height)
        {
            throw new ArgumentException("屏幕像素缓冲大小不正确。", nameof(pixels));
        }

        Bounds = bounds;
        DpiScale = dpiScale > 0 ? dpiScale : 1d;
        Image = image;
        Pixels = pixels;
        Stride = stride;
    }

    public Int32Rect Bounds { get; }

    public double DpiScale { get; }

    public BitmapSource Image { get; }

    public byte[] Pixels { get; }

    public int Stride { get; }

    public int Width => Bounds.Width;

    public int Height => Bounds.Height;

    public bool Contains(int screenX, int screenY) =>
        screenX >= Bounds.X &&
        screenX < Bounds.X + Bounds.Width &&
        screenY >= Bounds.Y &&
        screenY < Bounds.Y + Bounds.Height;

    public bool TryGetLocalPoint(int screenX, int screenY, out int localX, out int localY)
    {
        localX = screenX - Bounds.X;
        localY = screenY - Bounds.Y;
        return Contains(screenX, screenY);
    }

    public Color GetPixel(int localX, int localY)
    {
        var x = Math.Clamp(localX, 0, Width - 1);
        var y = Math.Clamp(localY, 0, Height - 1);
        var offset = y * Stride + x * 4;
        return Color.FromRgb(Pixels[offset + 2], Pixels[offset + 1], Pixels[offset]);
    }
}