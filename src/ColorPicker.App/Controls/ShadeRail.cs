using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Shapes;
using ColorPicker.App.Models;

namespace ColorPicker.App.Controls;

public sealed class ShadeRail : UserControl
{
    private const double RailHeight = 34;
    private const double RootHeight = 46;
    private const double MarkerTop = 37;
    private static readonly Color DefaultBaseColor = Color.FromRgb(0x80, 0x80, 0x80);
    private static readonly IReadOnlyList<Color> DefaultShades = ColorState.BuildShades(DefaultBaseColor);

    private readonly List<Border> _cells = [];
    private readonly Border _railFrame;
    private readonly Grid _selectionFrame;
    private readonly Border _selectionOuterRing;
    private readonly Border _selectionInnerRing;
    private readonly ScaleTransform _selectionScale;
    private readonly Canvas _overlayLayer;
    private readonly Grid _rootGrid;
    private readonly Grid _railSurface;
    private readonly Path _selectionMarker;
    private int _selectedIndex = ColorState.GetBaseShadeIndex(DefaultBaseColor);
    private int _baseIndex = ColorState.GetBaseShadeIndex(DefaultBaseColor);
    private bool _isDragging;
    private double _selectionFrameTargetLeft = double.NaN;

    public ShadeRail()
    {
        _rootGrid = new Grid
        {
            Height = RootHeight,
            ClipToBounds = false,
            Background = Brushes.Transparent
        };

        var dividerBrush = new SolidColorBrush(Color.FromArgb(0x28, 0x80, 0x80, 0x80));
        dividerBrush.Freeze();
        var outerBorderBrush = new SolidColorBrush(Color.FromArgb(0x4D, 0x80, 0x80, 0x80));
        outerBorderBrush.Freeze();

        _railFrame = new Border
        {
            Height = RailHeight,
            VerticalAlignment = VerticalAlignment.Top,
            CornerRadius = new CornerRadius(8),
            Background = CreateShadeBrush(DefaultShades),
            BorderThickness = new Thickness(1),
            BorderBrush = outerBorderBrush,
            ClipToBounds = true,
            IsHitTestVisible = false,
            UseLayoutRounding = false,
            SnapsToDevicePixels = false
        };

        _railSurface = new Grid
        {
            Height = RailHeight,
            VerticalAlignment = VerticalAlignment.Top,
            ClipToBounds = false,
            Background = Brushes.Transparent,
            IsHitTestVisible = false,
            UseLayoutRounding = false,
            SnapsToDevicePixels = false
        };

        for (var index = 0; index < DefaultShades.Count; index++)
        {
            _rootGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            _railSurface.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        }

        for (var index = 0; index < DefaultShades.Count; index++)
        {
            var isLast = index == DefaultShades.Count - 1;
            var cell = new Border
            {
                Height = RailHeight,
                VerticalAlignment = VerticalAlignment.Top,
                Background = Brushes.Transparent,
                CornerRadius = new CornerRadius(0),
                BorderThickness = isLast ? new Thickness(0) : new Thickness(0, 0, 1, 0),
                BorderBrush = isLast ? Brushes.Transparent : dividerBrush,
                IsHitTestVisible = false,
                UseLayoutRounding = false,
                SnapsToDevicePixels = false
            };

            Grid.SetColumn(cell, index);
            _railSurface.Children.Add(cell);
            _cells.Add(cell);
        }

        Grid.SetColumnSpan(_railFrame, DefaultShades.Count);
        Panel.SetZIndex(_railFrame, 0);
        _rootGrid.Children.Add(_railFrame);

        Grid.SetColumnSpan(_railSurface, DefaultShades.Count);
        Panel.SetZIndex(_railSurface, 1);
        _rootGrid.Children.Add(_railSurface);

        _overlayLayer = new Canvas
        {
            Height = RootHeight,
            ClipToBounds = false,
            IsHitTestVisible = false
        };
        Grid.SetColumnSpan(_overlayLayer, DefaultShades.Count);
        Panel.SetZIndex(_overlayLayer, 3);

        (_selectionFrame, _selectionOuterRing, _selectionInnerRing) = CreateSelectionFrame();
        _selectionScale = new ScaleTransform(1, 1);
        _selectionFrame.RenderTransform = _selectionScale;
        _selectionFrame.RenderTransformOrigin = new Point(0.5, 0.5);
        _overlayLayer.Children.Add(_selectionFrame);

        _selectionMarker = new Path
        {
            Width = 8,
            Height = 5,
            Data = Geometry.Parse("M 0,5 L 4,0 L 8,5 Z"),
            Stretch = Stretch.Fill,
            IsHitTestVisible = false,
            UseLayoutRounding = false
        };
        _selectionMarker.SetResourceReference(Shape.FillProperty, "MutedBrush");
        Canvas.SetTop(_selectionMarker, MarkerTop);
        _overlayLayer.Children.Add(_selectionMarker);

        _rootGrid.Children.Add(_overlayLayer);
        _rootGrid.LayoutUpdated += (_, _) => UpdateSelectionPosition();

        MouseLeftButtonDown += OnMouseLeftButtonDown;
        MouseMove += OnMouseMove;
        MouseLeftButtonUp += OnMouseLeftButtonUp;
        LostMouseCapture += OnLostMouseCapture;

        _railSurface.SizeChanged += (_, _) => UpdateRailSurfaceClip();
        Content = _rootGrid;
    }

    private void UpdateRailSurfaceClip()
    {
        if (_railSurface.ActualWidth <= 0 || _railSurface.ActualHeight <= 0)
        {
            _railSurface.Clip = null;
            return;
        }

        _railSurface.Clip = new RectangleGeometry(
            new Rect(0, 0, _railSurface.ActualWidth, _railSurface.ActualHeight),
            8,
            8);
    }

    internal Path SelectionMarker => _selectionMarker;

    internal IReadOnlyList<Border> Cells => _cells;

    internal Border RailFrame => _railFrame;

    internal int BaseIndex => _baseIndex;

    public event EventHandler<int>? SelectionChanged;

    public IReadOnlyList<Color> ShadeColors { get; private set; } = DefaultShades;

    public int SelectedIndex
    {
        get => _selectedIndex;
        set
        {
            var clamped = Math.Clamp(value, 0, _cells.Count - 1);
            var changed = clamped != _selectedIndex;
            _selectedIndex = clamped;
            UpdateSelectionPosition();
            if (changed)
            {
                SelectionChanged?.Invoke(this, _selectedIndex);
            }
        }
    }

    private void OnMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ChangedButton != MouseButton.Left)
        {
            return;
        }

        _isDragging = true;
        CaptureMouse();
        SelectFromPoint(e.GetPosition(_rootGrid));
        AnimateSelectionScale(1.18);
        e.Handled = true;
    }

    private void OnMouseMove(object sender, MouseEventArgs e)
    {
        if (_isDragging)
        {
            SelectFromPoint(e.GetPosition(_rootGrid));
        }
    }

    private void OnMouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        if (!_isDragging || e.ChangedButton != MouseButton.Left)
        {
            return;
        }

        SelectFromPoint(e.GetPosition(_rootGrid));
        EndDrag();
        e.Handled = true;
    }

    private void OnLostMouseCapture(object sender, MouseEventArgs e)
    {
        if (_isDragging)
        {
            EndDrag();
        }
    }

    private void EndDrag()
    {
        _isDragging = false;
        if (IsMouseCaptured)
        {
            ReleaseMouseCapture();
        }

        AnimateSelectionScale(1);
    }

    private void SelectFromPoint(Point point)
    {
        if (_rootGrid.ActualWidth <= 0)
        {
            return;
        }

        var index = Math.Clamp(
            (int)(point.X / _rootGrid.ActualWidth * _cells.Count),
            0,
            _cells.Count - 1);
        SelectedIndex = index;
    }

    private void AnimateSelectionScale(double target)
    {
        var expanding = target > 1;
        var animation = new DoubleAnimation(
            target,
            TimeSpan.FromMilliseconds(expanding ? 240 : 220))
        {
            EasingFunction = expanding
                ? new BackEase { EasingMode = EasingMode.EaseOut, Amplitude = 0.16 }
                : new QuinticEase { EasingMode = EasingMode.EaseOut }
        };
        _selectionScale.BeginAnimation(
            ScaleTransform.ScaleXProperty,
            animation,
            HandoffBehavior.SnapshotAndReplace);
        _selectionScale.BeginAnimation(
            ScaleTransform.ScaleYProperty,
            animation,
            HandoffBehavior.SnapshotAndReplace);
    }

    public void SetShadeColors(IReadOnlyList<Color> colors, int baseIndex)
    {
        if (colors.Count != _cells.Count)
        {
            throw new ArgumentException($"Shade color count must be {ColorState.ShadeCount}.", nameof(colors));
        }

        ShadeColors = colors;
        _baseIndex = Math.Clamp(baseIndex, 0, _cells.Count - 1);
        _railFrame.Background = CreateShadeBrush(colors);
        UpdateBaseMarkerPosition();
    }

    private static LinearGradientBrush CreateShadeBrush(IReadOnlyList<Color> colors)
    {
        var brush = new LinearGradientBrush
        {
            StartPoint = new Point(0, 0),
            EndPoint = new Point(1, 0),
            MappingMode = BrushMappingMode.RelativeToBoundingBox
        };

        var step = 1d / colors.Count;
        for (var index = 0; index < colors.Count; index++)
        {
            brush.GradientStops.Add(new GradientStop(colors[index], index * step));
            brush.GradientStops.Add(new GradientStop(colors[index], (index + 1) * step));
        }

        brush.Freeze();
        return brush;
    }

    private void UpdateSelectionPosition()
    {
        var selectedCell = _cells[_selectedIndex];
        if (selectedCell.ActualWidth <= 0)
        {
            return;
        }

        var frameWidth = selectedCell.ActualWidth;
        if (double.IsNaN(_selectionFrame.Width) ||
            Math.Abs(_selectionFrame.Width - frameWidth) > 0.001)
        {
            _selectionFrame.Width = frameWidth;
            var outerRadius = Math.Min(frameWidth, _selectionFrame.Height) / 2;
            _selectionOuterRing.CornerRadius = new CornerRadius(outerRadius);
            _selectionInnerRing.CornerRadius = new CornerRadius(Math.Max(0, outerRadius - 1.5));
        }

        var cellCenter = selectedCell.TranslatePoint(
            new Point(selectedCell.ActualWidth / 2, 0),
            _rootGrid).X;
        var frameTop = (selectedCell.ActualHeight - _selectionFrame.Height) / 2d;
        var frameLeft = cellCenter - frameWidth / 2;
        if (double.IsNaN(_selectionFrameTargetLeft))
        {
            Canvas.SetLeft(_selectionFrame, frameLeft);
            _selectionFrameTargetLeft = frameLeft;
        }
        else if (Math.Abs(_selectionFrameTargetLeft - frameLeft) > 0.001)
        {
            var currentFrameLeft = Canvas.GetLeft(_selectionFrame);
            if (double.IsNaN(currentFrameLeft))
            {
                currentFrameLeft = frameLeft;
            }

            _selectionFrameTargetLeft = frameLeft;
            var animation = new DoubleAnimation(
                currentFrameLeft,
                frameLeft,
                TimeSpan.FromMilliseconds(90))
            {
                EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseOut }
            };
            _selectionFrame.BeginAnimation(
                Canvas.LeftProperty,
                animation,
                HandoffBehavior.SnapshotAndReplace);
        }

        var currentFrameTop = Canvas.GetTop(_selectionFrame);
        if (double.IsNaN(currentFrameTop) || Math.Abs(currentFrameTop - frameTop) > 0.001)
        {
            Canvas.SetTop(_selectionFrame, frameTop);
        }

        UpdateBaseMarkerPosition();
    }

    private void UpdateBaseMarkerPosition()
    {
        var baseCell = _cells[_baseIndex];
        if (baseCell.ActualWidth <= 0)
        {
            return;
        }

        var baseCenter = baseCell.TranslatePoint(
            new Point(baseCell.ActualWidth / 2, 0),
            _rootGrid).X;
        var markerLeft = baseCenter - _selectionMarker.Width / 2;
        var currentMarkerLeft = Canvas.GetLeft(_selectionMarker);
        if (double.IsNaN(currentMarkerLeft) || Math.Abs(currentMarkerLeft - markerLeft) > 0.001)
        {
            Canvas.SetLeft(_selectionMarker, markerLeft);
        }
    }

    private static (Grid Frame, Border OuterRing, Border InnerRing) CreateSelectionFrame()
    {
        var frame = new Grid
        {
            Width = 16,
            Height = RailHeight + 4,
            IsHitTestVisible = false,
            Effect = new DropShadowEffect
            {
                Color = Colors.Black,
                BlurRadius = 6,
                ShadowDepth = 2,
                Direction = 270,
                Opacity = 0.24,
                RenderingBias = RenderingBias.Quality
            }
        };

        var outerRing = new Border
        {
            CornerRadius = new CornerRadius(8),
            BorderThickness = new Thickness(1.5),
            Background = Brushes.Transparent,
            IsHitTestVisible = false
        };
        outerRing.SetResourceReference(Border.BorderBrushProperty, "SelectionRingBrush");
        frame.Children.Add(outerRing);

        var innerRing = new Border
        {
            CornerRadius = new CornerRadius(6.5),
            BorderThickness = new Thickness(2),
            Margin = new Thickness(1.5),
            BorderBrush = Brushes.White,
            Background = Brushes.Transparent,
            IsHitTestVisible = false
        };
        frame.Children.Add(innerRing);
        return (frame, outerRing, innerRing);
    }
}
