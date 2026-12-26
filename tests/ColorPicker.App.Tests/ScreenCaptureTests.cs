using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using ColorPicker.App.Models;
using ColorPicker.App.Services;

namespace ColorPicker.App.Tests;

public class ScreenCaptureTests
{
    [Fact]
    public void CapturedMonitor_ReadsBgraPixelsAndClampsEdges()
    {
        var monitor = CreateMonitor(2, 2, new Int32Rect(-1920, -200, 2, 2), dpiScale: 1.5);
        monitor.Pixels[0] = 0x30;
        monitor.Pixels[1] = 0x20;
        monitor.Pixels[2] = 0x10;
        monitor.Pixels[8] = 0xAA;
        monitor.Pixels[9] = 0xBB;
        monitor.Pixels[10] = 0xCC;

        Assert.Equal(Color.FromRgb(0x10, 0x20, 0x30), monitor.GetPixel(0, 0));
        Assert.Equal(Color.FromRgb(0xCC, 0xBB, 0xAA), monitor.GetPixel(0, 1));
        Assert.Equal(monitor.GetPixel(0, 0), monitor.GetPixel(-10, -10));
        Assert.Equal(monitor.GetPixel(1, 1), monitor.GetPixel(10, 10));
    }

    [Fact]
    public void CapturedMonitor_ContainsHandlesNegativeCoordinatesAndExclusiveFarEdge()
    {
        var monitor = CreateMonitor(1920, 1080, new Int32Rect(-1920, -200, 1920, 1080));

        Assert.True(monitor.Contains(-1920, -200));
        Assert.True(monitor.Contains(-1, 879));
        Assert.False(monitor.Contains(0, 879));
        Assert.False(monitor.Contains(-1, 880));
        Assert.True(monitor.TryGetLocalPoint(-1919, -199, out var localX, out var localY));
        Assert.Equal(1, localX);
        Assert.Equal(1, localY);
    }

    [Fact]
    public void CaptureMagnifier_CentersSampleAndClampsAtEdges()
    {
        var monitor = CreateMonitor(100, 50, new Int32Rect(0, 0, 100, 50));

        var centered = CaptureMagnifier.Create(monitor, 50, 25);
        Assert.Equal(new Int32Rect(43, 18, 15, 15), centered.Crop);
        Assert.Equal(7, centered.MarkerColumn);
        Assert.Equal(7, centered.MarkerRow);

        var topLeft = CaptureMagnifier.Create(monitor, 0, 0);
        Assert.Equal(new Int32Rect(0, 0, 15, 15), topLeft.Crop);
        Assert.Equal(0, topLeft.MarkerColumn);
        Assert.Equal(0, topLeft.MarkerRow);

        var bottomRight = CaptureMagnifier.Create(monitor, 99, 49);
        Assert.Equal(new Int32Rect(85, 35, 15, 15), bottomRight.Crop);
        Assert.Equal(14, bottomRight.MarkerColumn);
        Assert.Equal(14, bottomRight.MarkerRow);
    }

    [Fact]
    public void CaptureMagnifier_UsesFullMonitorWhenSmallerThanGrid()
    {
        var monitor = CreateMonitor(5, 3, new Int32Rect(0, 0, 5, 3));

        var sample = CaptureMagnifier.Create(monitor, 4, 2);

        Assert.Equal(new Int32Rect(0, 0, 5, 3), sample.Crop);
        Assert.Equal(4, sample.MarkerColumn);
        Assert.Equal(2, sample.MarkerRow);
    }

    [Fact]
    public void FindMonitorIndex_SelectsMonitorAcrossNegativeVirtualCoordinates()
    {
        var left = CreateMonitor(1920, 1080, new Int32Rect(-1920, 0, 1920, 1080));
        var primary = CreateMonitor(2560, 1440, new Int32Rect(0, 0, 2560, 1440));
        var monitors = new CapturedMonitor[] { left, primary };

        Assert.Equal(0, ScreenCaptureSession.FindMonitorIndex(monitors, -1, 500));
        Assert.Equal(1, ScreenCaptureSession.FindMonitorIndex(monitors, 0, 500));
        Assert.Equal(1, ScreenCaptureSession.FindMonitorIndex(monitors, 2559, 1439));
        Assert.Equal(0, ScreenCaptureSession.FindMonitorIndex(monitors, 3000, 3000));
    }

    [Fact]
    public void MagnifierZoom_AdjustsInStepsAndClampsRange()
    {
        Assert.Equal(1, MagnifierZoom.Default, 3);
        Assert.Equal(1.25, MagnifierZoom.Adjust(1d, 120), 3);
        Assert.Equal(1d, MagnifierZoom.Adjust(1d, -120), 3);
        Assert.Equal(1d, MagnifierZoom.Adjust(1d, -120), 3);
        Assert.Equal(2.75, MagnifierZoom.Adjust(2.5, 120), 3);
        Assert.Equal(3d, MagnifierZoom.Adjust(3d, 120), 3);
        Assert.Equal(1.25, MagnifierZoom.Adjust(double.NaN, 120), 3);
        Assert.Equal(1, MagnifierZoom.Adjust(double.NaN, 0), 3);
        Assert.Equal(1d, MagnifierZoom.Adjust(1d, 0), 3);
    }

    [Fact]
    public void MagnifierZoom_ResizesPreviewAndPanelTogether()
    {
        Assert.Equal(130, MagnifierZoom.ResolvePreviewSize(0.75), 3);
        Assert.Equal(325, MagnifierZoom.ResolvePreviewSize(2.5), 3);
        Assert.Equal(390, MagnifierZoom.ResolvePreviewSize(10), 3);
        Assert.Equal(130, MagnifierZoom.ResolvePreviewSize(MagnifierZoom.Default), 3);
        Assert.Equal(341, MagnifierZoom.ResolvePanelWidth(2.5), 3);
        Assert.Equal(404, MagnifierZoom.ResolvePanelHeight(2.5), 3);
        Assert.Equal(419, MagnifierZoom.ResolvePanelHeight(2.5, stackedHints: true), 3);
        Assert.Equal(209, MagnifierZoom.ResolvePanelHeight(1), 3);
        Assert.Equal(209, MagnifierZoom.ResolvePanelHeight(MagnifierZoom.Default), 3);
        Assert.False(MagnifierZoom.CanShareHintLine(146, 120, 120));
        Assert.True(MagnifierZoom.CanShareHintLine(276, 120, 120));
    }

    [Fact]
    public void CaptureKeyboardNavigation_MovesAndClampsSamplePoint()
    {
        CaptureKeyboardNavigation.Move(50, 50, -1, -1, 100, 80, out var upLeftX, out var upLeftY);
        Assert.Equal(49, upLeftX);
        Assert.Equal(49, upLeftY);

        CaptureKeyboardNavigation.Move(0, 0, -10, -10, 100, 80, out var clampedMinX, out var clampedMinY);
        Assert.Equal(0, clampedMinX);
        Assert.Equal(0, clampedMinY);

        CaptureKeyboardNavigation.Move(99, 79, 10, 10, 100, 80, out var clampedMaxX, out var clampedMaxY);
        Assert.Equal(99, clampedMaxX);
        Assert.Equal(79, clampedMaxY);
    }

    [Fact]
    public void CaptureKeyboardNavigation_IgnoresMouseJitterAndReleasesAfterLargeMove()
    {
        Assert.False(CaptureKeyboardNavigation.ShouldReleaseMouseLock(512, 300, 510, 302));
        Assert.True(CaptureKeyboardNavigation.ShouldReleaseMouseLock(530, 300, 510, 302));
        Assert.True(CaptureKeyboardNavigation.ShouldReleaseMouseLock(510, 285, 510, 302));
    }

    [Theory]
    [InlineData(0, 0, 0, true)]
    [InlineData(0, 0, 128, true)]
    [InlineData(255, 255, 255, false)]
    [InlineData(240, 240, 240, false)]
    public void CaptureMarkerContrast_SelectsHigherContrastTone(int red, int green, int blue, bool useLightMarker)
    {
        var sample = Color.FromRgb((byte)red, (byte)green, (byte)blue);

        Assert.Equal(useLightMarker, CaptureMarkerContrast.UseLightMarker(sample));
    }

    [Fact]
    public void EnumerateMonitors_ReturnsValidDesktopBoundsAndDpi()
    {
        var monitors = ScreenCaptureService.EnumerateMonitors();

        Assert.NotEmpty(monitors);
        Assert.All(monitors, monitor =>
        {
            Assert.True(monitor.Bounds.Width > 0);
            Assert.True(monitor.Bounds.Height > 0);
            Assert.True(monitor.DpiScale >= 1d);
        });
    }

    private static CapturedMonitor CreateMonitor(
        int width,
        int height,
        Int32Rect bounds,
        double dpiScale = 1d)
    {
        var stride = width * 4;
        var pixels = new byte[stride * height];
        var image = BitmapSource.Create(
            width,
            height,
            96,
            96,
            PixelFormats.Bgr32,
            palette: null,
            pixels,
            stride);
        image.Freeze();
        return new CapturedMonitor(bounds, dpiScale, image, pixels, stride);
    }
}
