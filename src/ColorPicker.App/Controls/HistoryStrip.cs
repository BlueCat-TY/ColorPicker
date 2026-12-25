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
    private const double SlotHeight = 26;
    private const double SwatchRadius = 8;
    private readonly Grid _rootGrid;

    public HistoryStrip()
    {
        _rootGrid = new Grid { Height = SlotHeight, MinHeight = SlotHeight };
        Content = _rootGrid;
        SetHistoryColors([]);
    }

    public event EventHandler<int>? ColorSelected;

    public void SetHistoryColors(IReadOnlyList<Color> colors, Color? selectedColor = null)
    {
        _rootGrid.ColumnDefinitions.Clear();
        _rootGrid.Children.Clear();

        for (var index = 0; index < SlotCount; index++)
        {
            _rootGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            if (index < SlotCount - 1)
            {
                _rootGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(SlotGap) });
            }
        }

        for (var index = 0; index < SlotCount; index++)
        {
            FrameworkElement slot = index < Math.Min(colors.Count, SlotCount)
                ? CreateSwatch(colors[index], selectedColor, index)
                : CreatePlaceholder();
            Grid.SetColumn(slot, index * 2);
            _rootGrid.Children.Add(slot);
        }
    }

    private FrameworkElement CreateSwatch(Color color, Color? selectedColor, int index)
    {
        var cell = new Grid
        {
            Height = SlotHeight,
            Background = Brushes.Transparent,
            Cursor = Cursors.Hand
        };

        var swatch = new Border
        {
            Height = SlotHeight,
            CornerRadius = new CornerRadius(SwatchRadius),
            BorderThickness = new Thickness(1),
            Background = CreateFrozenBrush(color)
        };
        swatch.SetResourceReference(Border.BorderBrushProperty, "SwatchBorderBrush");
        cell.Children.Add(swatch);

        if (selectedColor.HasValue && SameColor(color, selectedColor.Value))
        {
            var gapRing = new Border
            {
                CornerRadius = new CornerRadius(9.5),
                BorderThickness = new Thickness(1.5),
                Margin = new Thickness(-0.75),
                IsHitTestVisible = false
            };
            gapRing.SetResourceReference(Border.BorderBrushProperty, "CardBackgroundBrush");
            cell.Children.Add(gapRing);

            var inkRing = new Border
            {
                CornerRadius = new CornerRadius(10),
                BorderThickness = new Thickness(1.5),
                Margin = new Thickness(-1.5),
                IsHitTestVisible = false
            };
            inkRing.SetResourceReference(Border.BorderBrushProperty, "TextBrush");
            cell.Children.Add(inkRing);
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

    private static FrameworkElement CreatePlaceholder()
    {
        var placeholder = new Rectangle
        {
            Height = SlotHeight,
            RadiusX = SwatchRadius,
            RadiusY = SwatchRadius,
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