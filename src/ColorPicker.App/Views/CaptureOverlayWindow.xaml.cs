using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using ColorPicker.App.Models;
using ColorPicker.App.Services;

namespace ColorPicker.App.Views;

public partial class CaptureOverlayWindow : Window
{
    private const double EdgePadding = 8;
    private const double PointerOffset = 24;
    private const double FallbackPanelHeight = 209;
    private static readonly IntPtr TopmostWindow = new(-1);
    private const uint SwpNoActivate = 0x0010;
    private const uint SwpShowWindow = 0x0040;
    private static readonly Brush LightMarkerBrush = CreateFrozenBrush(Colors.White);
    private static readonly Brush DarkMarkerBrush = CreateFrozenBrush(Colors.Black);
    private static readonly Brush LightMarkerFillBrush = CreateFrozenBrush(Color.FromArgb(0x30, 0xFF, 0xFF, 0xFF));
    private static readonly Brush DarkMarkerFillBrush = CreateFrozenBrush(Color.FromArgb(0x30, 0x00, 0x00, 0x00));

    private readonly CapturedMonitor _monitor;
    private Color _currentColor;
    private bool _hasSample;
    private double _magnifierZoom = MagnifierZoom.Default;
    private int _lastLocalX = -1;
    private int _lastLocalY = -1;
    private int _lockedCursorX = int.MinValue;
    private int _lockedCursorY = int.MinValue;
    private int _keyboardX;
    private int _keyboardY;
    private bool _keyboardLocked;
    private bool _rightButtonDown;

    internal CaptureOverlayWindow(CapturedMonitor monitor)
    {
        _monitor = monitor;
        InitializeComponent();
        ScreenshotImage.Source = monitor.Image;
        Width = monitor.Bounds.Width / monitor.DpiScale;
        Height = monitor.Bounds.Height / monitor.DpiScale;
        Left = monitor.Bounds.X / monitor.DpiScale;
        Top = monitor.Bounds.Y / monitor.DpiScale;
        Loaded += (_, _) => RefreshPointer();
    }

    internal CapturedMonitor Monitor => _monitor;

    public event Action<Color>? ColorSelected;

    public event Action? CaptureCancelled;

    internal void RefreshPointer()
    {
        ResetKeyboardLock();
        UpdateSampleFromCursor();
    }

    private void ResetKeyboardLock()
    {
        _keyboardLocked = false;
        _lockedCursorX = int.MinValue;
        _lockedCursorY = int.MinValue;
        _lastLocalX = -1;
        _lastLocalY = -1;
    }

    public void PlaceOnMonitor()
    {
        var handle = new WindowInteropHelper(this).Handle;
        if (handle == IntPtr.Zero)
        {
            return;
        }

        SetWindowPos(
            handle,
            TopmostWindow,
            _monitor.Bounds.X,
            _monitor.Bounds.Y,
            _monitor.Bounds.Width,
            _monitor.Bounds.Height,
            SwpNoActivate | SwpShowWindow);
    }


    private void OnMouseMove(object sender, MouseEventArgs e)
    {
        if (_keyboardLocked)
        {
            if (!ScreenCaptureService.TryGetCursorPosition(out var cursorX, out var cursorY))
            {
                return;
            }

            if (!CaptureKeyboardNavigation.ShouldReleaseMouseLock(
                    cursorX,
                    cursorY,
                    _lockedCursorX,
                    _lockedCursorY))
            {
                return;
            }

            ResetKeyboardLock();
        }

        UpdateSampleFromCursor();
    }

    private void OnPreviewMouseWheel(object sender, MouseWheelEventArgs e)
    {
        if (e.Delta == 0)
        {
            return;
        }

        e.Handled = true;
        var nextZoom = MagnifierZoom.Adjust(_magnifierZoom, e.Delta);
        if (Math.Abs(nextZoom - _magnifierZoom) < 0.0001)
        {
            return;
        }

        _magnifierZoom = nextZoom;
        RefreshPointer();
    }

    private void OnMouseLeave(object sender, MouseEventArgs e)
    {
        if (!IsMouseOver)
        {
            HidePointer();
        }
    }

    private void OnMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        UpdateSampleFromCursor();
        if (!_hasSample)
        {
            return;
        }

        e.Handled = true;
        ColorSelected?.Invoke(_currentColor);
    }

    private void OnPreviewMouseRightButtonDown(object sender, MouseButtonEventArgs e)
    {
        e.Handled = true;
        _rightButtonDown = true;
        if (!IsMouseCaptured)
        {
            Mouse.Capture(this, CaptureMode.Element);
        }
    }

    private void OnPreviewMouseRightButtonUp(object sender, MouseButtonEventArgs e)
    {
        e.Handled = true;
        if (!_rightButtonDown)
        {
            return;
        }

        _rightButtonDown = false;
        if (IsMouseCaptured)
        {
            Mouse.Capture(this, CaptureMode.None);
        }

        CaptureCancelled?.Invoke();
    }

    private void OnPreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape)
        {
            e.Handled = true;
            CaptureCancelled?.Invoke();
            return;
        }

        if (TryGetDirectionStep(e.Key, Keyboard.Modifiers, out var deltaX, out var deltaY))
        {
            e.Handled = true;
            if (!_hasSample)
            {
                UpdateSampleFromCursor();
            }

            if (!_hasSample)
            {
                return;
            }

            if (!_keyboardLocked)
            {
                _keyboardX = _lastLocalX;
                _keyboardY = _lastLocalY;
                if (ScreenCaptureService.TryGetCursorPosition(out var cursorX, out var cursorY))
                {
                    _lockedCursorX = cursorX;
                    _lockedCursorY = cursorY;
                }

                _keyboardLocked = true;
            }

            CaptureKeyboardNavigation.Move(
                _keyboardX,
                _keyboardY,
                deltaX,
                deltaY,
                _monitor.Width,
                _monitor.Height,
                out _keyboardX,
                out _keyboardY);
            RenderSample(_keyboardX, _keyboardY);
            return;
        }

        if (e.Key is Key.Enter or Key.Space)
        {
            if (!_hasSample)
            {
                UpdateSampleFromCursor();
            }

            if (_hasSample)
            {
                e.Handled = true;
                ColorSelected?.Invoke(_currentColor);
            }
        }
    }

    private void UpdateSampleFromCursor()
    {
        if (!ScreenCaptureService.TryGetCursorPosition(out var screenX, out var screenY) ||
            !_monitor.TryGetLocalPoint(screenX, screenY, out var localX, out var localY))
        {
            HidePointer();
            return;
        }

        if (_hasSample && !_keyboardLocked && localX == _lastLocalX && localY == _lastLocalY)
        {
            return;
        }

        RenderSample(localX, localY);
    }

    private static bool TryGetDirectionStep(Key key, ModifierKeys modifiers, out int deltaX, out int deltaY)
    {
        var step = CaptureKeyboardNavigation.ResolveStep((modifiers & ModifierKeys.Shift) != 0);
        deltaX = 0;
        deltaY = 0;
        switch (key)
        {
            case Key.Left:
                deltaX = -step;
                return true;
            case Key.Right:
                deltaX = step;
                return true;
            case Key.Up:
                deltaY = -step;
                return true;
            case Key.Down:
                deltaY = step;
                return true;
            default:
                return false;
        }
    }

    private void RenderSample(int localX, int localY)
    {
        _lastLocalX = localX;
        _lastLocalY = localY;
        _hasSample = true;

        var sample = CaptureMagnifier.Create(_monitor, localX, localY);
        _currentColor = sample.Color;
        var windowWidth = ActualWidth > 0 ? ActualWidth : Width;
        var windowHeight = ActualHeight > 0 ? ActualHeight : Height;
        var pointerX = Math.Clamp((localX + 0.5) / _monitor.DpiScale, 0, windowWidth);
        var pointerY = Math.Clamp((localY + 0.5) / _monitor.DpiScale, 0, windowHeight);

        UpdateMarkerContrast(sample.Color);
        UpdateGuides(pointerX, pointerY, windowHeight);
        UpdateMagnifier(sample, pointerX, pointerY, windowWidth, windowHeight);
        MagnifierHexText.Text = $"{ColorFormatter.ToHex(_currentColor)}  {_magnifierZoom:0.##}×";
    }

    private void UpdateMarkerContrast(Color sampleColor)
    {
        var useLightMarker = CaptureMarkerContrast.UseLightMarker(sampleColor);
        var primary = useLightMarker ? LightMarkerBrush : DarkMarkerBrush;
        var halo = useLightMarker ? DarkMarkerBrush : LightMarkerBrush;
        var fill = useLightMarker ? LightMarkerFillBrush : DarkMarkerFillBrush;

        SampleMarkerPrimary.BorderBrush = primary;
        SampleMarkerPrimary.Background = fill;
        SampleMarkerHalo.BorderBrush = halo;
        MagnifierMarkerPrimary.BorderBrush = primary;
        MagnifierMarkerPrimary.Background = fill;
        MagnifierMarkerHalo.BorderBrush = halo;
    }

    private static Brush CreateFrozenBrush(Color color)
    {
        var brush = new SolidColorBrush(color);
        brush.Freeze();
        return brush;
    }

    private void UpdateGuides(double pointerX, double pointerY, double windowHeight)
    {
        VerticalShadow.X1 = pointerX;
        VerticalShadow.X2 = pointerX;
        VerticalShadow.Y1 = 0;
        VerticalShadow.Y2 = windowHeight;
        HorizontalShadow.X1 = 0;
        HorizontalShadow.X2 = ActualWidth > 0 ? ActualWidth : Width;
        HorizontalShadow.Y1 = pointerY;
        HorizontalShadow.Y2 = pointerY;

        VerticalGuide.X1 = pointerX;
        VerticalGuide.X2 = pointerX;
        VerticalGuide.Y1 = 0;
        VerticalGuide.Y2 = windowHeight;
        HorizontalGuide.X1 = 0;
        HorizontalGuide.X2 = ActualWidth > 0 ? ActualWidth : Width;
        HorizontalGuide.Y1 = pointerY;
        HorizontalGuide.Y2 = pointerY;

        Canvas.SetLeft(SampleMarker, pointerX - SampleMarker.Width / 2);
        Canvas.SetTop(SampleMarker, pointerY - SampleMarker.Height / 2);

        VerticalShadow.Visibility = Visibility.Visible;
        HorizontalShadow.Visibility = Visibility.Visible;
        VerticalGuide.Visibility = Visibility.Visible;
        HorizontalGuide.Visibility = Visibility.Visible;
        SampleMarker.Visibility = Visibility.Visible;
    }

    private void UpdateMagnifier(
        MagnifierSample sample,
        double pointerX,
        double pointerY,
        double windowWidth,
        double windowHeight)
    {
        MagnifierImage.Source = new CroppedBitmap(_monitor.Image, sample.Crop);

        var previewSize = MagnifierZoom.ResolvePreviewSize(_magnifierZoom);
        MagnifierGrid.Width = previewSize;
        MagnifierGrid.Height = previewSize;
        var panelWidth = MagnifierZoom.ResolvePanelWidth(_magnifierZoom);
        MagnifierPanel.Width = panelWidth;
        UpdateMagnifierHints(panelWidth);

        var cellWidth = previewSize / sample.Crop.Width;
        var cellHeight = previewSize / sample.Crop.Height;
        MagnifierMarker.Width = cellWidth;
        MagnifierMarker.Height = cellHeight;
        var markerThickness = Math.Clamp(Math.Min(cellWidth, cellHeight) / 8d, 1.5, 3d);
        MagnifierMarkerPrimary.BorderThickness = new Thickness(markerThickness);
        MagnifierMarkerHalo.BorderThickness = new Thickness(markerThickness + 2);
        MagnifierMarkerHalo.Margin = new Thickness(-(markerThickness + 0.5));
        Canvas.SetLeft(MagnifierMarker, sample.MarkerColumn * cellWidth);
        Canvas.SetTop(MagnifierMarker, sample.MarkerRow * cellHeight);

        var panelHeight = MagnifierZoom.ResolvePanelHeight(
            _magnifierZoom,
            MagnifierHintPanel.Orientation == Orientation.Vertical);
        var left = pointerX + PointerOffset;
        if (left + panelWidth > windowWidth - EdgePadding)
        {
            left = pointerX - panelWidth - PointerOffset;
        }

        var top = pointerY + PointerOffset;
        if (top + panelHeight > windowHeight - EdgePadding)
        {
            top = pointerY - panelHeight - PointerOffset;
        }

        var maxLeft = Math.Max(EdgePadding, windowWidth - panelWidth - EdgePadding);
        var maxTop = Math.Max(EdgePadding, windowHeight - panelHeight - EdgePadding);
        Canvas.SetLeft(MagnifierPanel, Math.Clamp(left, EdgePadding, maxLeft));
        Canvas.SetTop(MagnifierPanel, Math.Clamp(top, EdgePadding, maxTop));
        MagnifierPanel.Visibility = Visibility.Visible;
    }

    private void UpdateMagnifierHints(double panelWidth)
    {
        MagnifierWheelHint.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
        MagnifierArrowHint.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
        var shareLine = MagnifierZoom.CanShareHintLine(
            panelWidth,
            MagnifierWheelHint.DesiredSize.Width,
            MagnifierArrowHint.DesiredSize.Width);
        var orientation = shareLine ? Orientation.Horizontal : Orientation.Vertical;

        if (MagnifierHintPanel.Orientation == orientation)
        {
            return;
        }

        MagnifierHintPanel.Orientation = orientation;
        MagnifierArrowHint.Margin = shareLine
            ? new Thickness(MagnifierZoom.HintGap, 0, 0, 0)
            : new Thickness(0, 2, 0, 0);
        MagnifierHintPanel.InvalidateMeasure();
    }

    private void HidePointer()
    {
        _hasSample = false;
        ResetKeyboardLock();
        VerticalShadow.Visibility = Visibility.Collapsed;
        HorizontalShadow.Visibility = Visibility.Collapsed;
        VerticalGuide.Visibility = Visibility.Collapsed;
        HorizontalGuide.Visibility = Visibility.Collapsed;
        SampleMarker.Visibility = Visibility.Collapsed;
        MagnifierPanel.Visibility = Visibility.Collapsed;
    }

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SetWindowPos(
        IntPtr windowHandle,
        IntPtr insertAfter,
        int x,
        int y,
        int width,
        int height,
        uint flags);
}
