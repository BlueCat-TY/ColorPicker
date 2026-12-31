using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Shapes;

namespace ColorPicker.App.Controls;

public sealed class HistoryStrip : UserControl
{
    private const int SlotCount = 11;
    private const double SlotGap = 5;
    private const double DefaultSlotHeight = 26;
    private const double DefaultSwatchRadius = 8;
    private readonly Grid _rootGrid;
    private IReadOnlyList<Color> _colors = [];
    private Color? _selectedColor;
    private double? _squareSize;
    private bool _isReadOnly;

    public HistoryStrip()
    {
        _rootGrid = new Grid { Height = DefaultSlotHeight, MinHeight = DefaultSlotHeight };
        Content = _rootGrid;
        SetHistoryColors([]);
    }

    public double SquareSize
    {
        get => _squareSize ?? 0;
        set
        {
            var normalized = value > 0 ? value : 0;
            if (Math.Abs((_squareSize ?? 0) - normalized) < 0.01)
            {
                return;
            }

            _squareSize = normalized > 0 ? normalized : null;
            var slotSize = _squareSize ?? DefaultSlotHeight;
            _rootGrid.Height = slotSize;
            _rootGrid.MinHeight = slotSize;
            SetHistoryColors(_colors, _selectedColor);
        }
    }

    public bool IsReadOnly
    {
        get => _isReadOnly;
        set
        {
            if (_isReadOnly == value)
            {
                return;
            }

            _isReadOnly = value;
            SetHistoryColors(_colors, _selectedColor);
        }
    }

    public event EventHandler<int>? ColorSelected;

    public void SetHistoryColors(IReadOnlyList<Color> colors, Color? selectedColor = null)
    {
        _colors = colors;
        _selectedColor = selectedColor;
        _rootGrid.ColumnDefinitions.Clear();
        _rootGrid.Children.Clear();

        var slotHeight = _squareSize ?? DefaultSlotHeight;
        var swatchRadius = _squareSize.HasValue
            ? Math.Round(slotHeight * 0.28, 1)
            : DefaultSwatchRadius;
        _rootGrid.HorizontalAlignment = _squareSize.HasValue
            ? HorizontalAlignment.Left
            : HorizontalAlignment.Stretch;

        for (var index = 0; index < SlotCount; index++)
        {
            _rootGrid.ColumnDefinitions.Add(new ColumnDefinition
            {
                Width = _squareSize.HasValue
                    ? new GridLength(_squareSize.Value)
                    : new GridLength(1, GridUnitType.Star)
            });
            if (index < SlotCount - 1)
            {
                _rootGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(SlotGap) });
            }
        }

        for (var index = 0; index < SlotCount; index++)
        {
            var highlight = _isReadOnly ? null : selectedColor;
            FrameworkElement slot = index < Math.Min(colors.Count, SlotCount)
                ? CreateSwatch(colors[index], highlight, index, slotHeight, swatchRadius)
                : CreatePlaceholder(slotHeight, swatchRadius);
            Grid.SetColumn(slot, index * 2);
            _rootGrid.Children.Add(slot);
        }
    }

    private FrameworkElement CreateSwatch(
        Color color,
        Color? selectedColor,
        int index,
        double slotHeight,
        double swatchRadius)
    {
        var cell = new Grid
        {
            Height = slotHeight,
            Background = Brushes.Transparent,
            Cursor = _isReadOnly ? Cursors.Arrow : Cursors.Hand
        };

        var swatch = new Border
        {
            Height = slotHeight,
            CornerRadius = new CornerRadius(swatchRadius),
            BorderThickness = new Thickness(1),
            Background = CreateFrozenBrush(color)
        };
        swatch.SetResourceReference(Border.BorderBrushProperty, "SwatchBorderBrush");
        cell.Children.Add(swatch);

        if (selectedColor.HasValue && SameColor(color, selectedColor.Value))
        {
            var ringThickness = Math.Clamp(slotHeight / 17d, 1d, 1.5d);
            var gapRing = new Border
            {
                CornerRadius = new CornerRadius(swatchRadius + ringThickness),
                BorderThickness = new Thickness(ringThickness),
                Margin = new Thickness(-ringThickness / 2),
                IsHitTestVisible = false
            };
            gapRing.SetResourceReference(Border.BorderBrushProperty, "CardBackgroundBrush");
            cell.Children.Add(gapRing);

            var inkRing = new Border
            {
                CornerRadius = new CornerRadius(swatchRadius + ringThickness * 1.5),
                BorderThickness = new Thickness(ringThickness),
                Margin = new Thickness(-ringThickness),
                IsHitTestVisible = false
            };
            inkRing.SetResourceReference(Border.BorderBrushProperty, "TextBrush");
            cell.Children.Add(inkRing);
        }

        if (_isReadOnly)
        {
            return cell;
        }

        var translate = new TranslateTransform();
        cell.RenderTransform = translate;
        cell.MouseEnter += (_, _) =>
        {
            cell.Effect = new DropShadowEffect
            {
                Color = Colors.Black,
                BlurRadius = 6,
                ShadowDepth = 1,
                Direction = 270,
                Opacity = 0.18,
                RenderingBias = RenderingBias.Quality
            };
            var animation = new DoubleAnimation(-0.7, TimeSpan.FromMilliseconds(130))
            {
                EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
            };
            translate.BeginAnimation(TranslateTransform.YProperty, animation, HandoffBehavior.SnapshotAndReplace);
        };
        cell.MouseLeave += (_, _) =>
        {
            cell.Effect = null;
            var animation = new DoubleAnimation(0, TimeSpan.FromMilliseconds(120))
            {
                EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
            };
            translate.BeginAnimation(TranslateTransform.YProperty, animation, HandoffBehavior.SnapshotAndReplace);
        };
        cell.MouseLeftButtonUp += (_, _) => ColorSelected?.Invoke(cell, index);
        return cell;
    }

    private static FrameworkElement CreatePlaceholder(double slotHeight, double swatchRadius)
    {
        var placeholder = new Rectangle
        {
            Height = slotHeight,
            RadiusX = swatchRadius,
            RadiusY = swatchRadius,
            StrokeThickness = 1,
            StrokeDashArray = new DoubleCollection { 3, 2.5 },
            StrokeDashCap = PenLineCap.Round,
            Fill = Brushes.Transparent,
            IsHitTestVisible = false,
            SnapsToDevicePixels = true
        };
        placeholder.SetResourceReference(Shape.StrokeProperty, "SwatchEmptyBrush");
        return placeholder;
    }

    private static SolidColorBrush CreateFrozenBrush(Color color)
    {
        var brush = new SolidColorBrush(color);
        brush.Freeze();
        return brush;
    }

    private static bool SameColor(Color first, Color second) =>
        first.R == second.R && first.G == second.G && first.B == second.B;
}
