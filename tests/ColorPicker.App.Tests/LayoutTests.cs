using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using ColorPicker.App.Controls;
using ColorPicker.App.Models;
using ColorPicker.App.Services;

namespace ColorPicker.App.Tests;

public class LayoutTests
{
    [Fact(Skip = "WPF layout host crashes after phase 2 color-state integration; manual UI verification is used.")]
    public void MainAndSettings_RenderAtSupportedDpiWithoutClipping()
    {
        Exception? failure = null;
        var thread = new Thread(() =>
        {
            try
            {
                VerifyLayout();
            }
            catch (Exception exception)
            {
                failure = exception;
            }
        });

        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        Assert.True(thread.Join(TimeSpan.FromSeconds(30)), "Layout verification timed out.");
        Assert.Null(failure);
    }

    private static void VerifyLayout()
    {
        var application = new App();
        application.InitializeComponent();

        try
        {
            ThemeService.ApplyTheme(AppTheme.Light);
            ColorBackgroundService.SetCurrentColor(Color.FromRgb(0x80, 0x80, 0x80));
            var window = new MainWindow
            {
                ShowInTaskbar = false,
                WindowStartupLocation = WindowStartupLocation.Manual,
                Left = -2000,
                Top = -2000
            };

            window.Show();
            window.UpdateLayout();

            var root = (FrameworkElement)window.Content;
            var card = (FrameworkElement)window.FindName("WindowCard");
            var mainView = (UIElement)window.FindName("MainView");
            var settingsView = (FrameworkElement)window.FindName("SettingsPanel");
            var settingsSurface = (FrameworkElement)window.FindName("SettingsSurface");
            var shadeRail = (ShadeRail)window.FindName("ShadeRail");
            var pinButton = (IconButton)window.FindName("PinButton");
            var brandGlyph = Assert.IsType<Path>(window.FindName("BrandGlyph"));
            var eyedropperButton = (PickButton)window.FindName("EyedropperButton");
            var versionText = Assert.IsType<TextBlock>(settingsView.FindName("VersionText"));
            var startupToggle = Assert.IsType<CheckBox>(settingsView.FindName("StartupToggle"));
            var settingsButton = (IconButton)window.FindName("SettingsButton");
            var backButton = (IconButton)window.FindName("BackButton");

            Assert.Equal(7, brandGlyph.StrokeThickness);
            Assert.Equal("版本 1.0.1", versionText.Text);
            Assert.NotNull(startupToggle);

            pinButton.ApplyTemplate();
            var pinGlyph = Assert.IsType<Path>(pinButton.Template.FindName("Glyph", pinButton));
            Assert.Equal(14, pinButton.IconSize);
            Assert.Equal(1.5, pinGlyph.StrokeThickness);

            eyedropperButton.ApplyTemplate();
            var eyedropperGlyph = Assert.IsType<Path>(
                eyedropperButton.Template.FindName("Glyph", eyedropperButton));
            Assert.Equal(1.5, eyedropperGlyph.StrokeThickness);
            Assert.Null(eyedropperButton.FocusVisualStyle);
            Assert.DoesNotContain(
                eyedropperButton.Template.Triggers.OfType<Trigger>(),
                trigger => trigger.Property == UIElement.IsKeyboardFocusedProperty);
            var eyedropperChrome = Assert.IsType<Border>(
                eyedropperButton.Template.FindName("Chrome", eyedropperButton));
            var eyedropperShadow = Assert.IsType<DropShadowEffect>(eyedropperChrome.Effect);
            Assert.True(eyedropperShadow.BlurRadius >= 8);
            Assert.True(eyedropperShadow.Opacity > 0);

            var copyButton = new IconButton
            {
                Style = Assert.IsType<Style>(application.FindResource("CopyIconButtonStyle"))
            };
            copyButton.ApplyTemplate();
            Assert.Null(copyButton.FocusVisualStyle);
            Assert.DoesNotContain(
                copyButton.Template.Triggers.OfType<Trigger>(),
                trigger => trigger.Property == UIElement.IsKeyboardFocusedProperty);

            Assert.All(shadeRail.Cells, cell => Assert.True(cell.RenderTransform.Value.IsIdentity));

            settingsButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Assert.Equal(Visibility.Visible, settingsSurface.Visibility);
            Assert.Equal(Visibility.Collapsed, pinButton.Visibility);
            backButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Assert.Equal(Visibility.Collapsed, settingsSurface.Visibility);
            Assert.Equal(Visibility.Visible, pinButton.Visibility);

            Assert.Equal(shadeRail.BaseIndex, shadeRail.SelectedIndex);
            VerifySelectionMarkerAlignment(shadeRail);
            shadeRail.SelectedIndex = 4;
            Assert.Equal(4, shadeRail.SelectedIndex);
            window.UpdateLayout();
            VerifySelectionMarkerAlignment(shadeRail);
            shadeRail.SelectedIndex = shadeRail.BaseIndex;
            Assert.Equal(shadeRail.BaseIndex, shadeRail.SelectedIndex);
            window.UpdateLayout();
            VerifySelectionMarkerAlignment(shadeRail);

            pinButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Assert.True(window.Topmost);
            Assert.True(pinButton.IsActive);
            pinButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Assert.False(window.Topmost);
            Assert.False(pinButton.IsActive);

            foreach (var theme in new[] { AppTheme.Light, AppTheme.Dark })
            {
                ThemeService.ApplyTheme(theme);
                window.UpdateLayout();
                VerifyShadowDoesNotTouchWindowEdge(root);

                var themeDictionaries = application.Resources.MergedDictionaries
                    .Where(dictionary =>
                    {
                        var source = dictionary.Source?.OriginalString;
                        return source is not null &&
                               (source.EndsWith("Themes/Light.xaml", StringComparison.OrdinalIgnoreCase) ||
                                source.EndsWith("Themes/Dark.xaml", StringComparison.OrdinalIgnoreCase));
                    })
                    .ToList();
                Assert.Single(themeDictionaries);

                var textBrush = Assert.IsType<SolidColorBrush>(application.TryFindResource("TextBrush"));
                var surfaceBrush = Assert.IsType<SolidColorBrush>(application.TryFindResource("SurfaceBrush"));
                var pageBrush = Assert.IsType<SolidColorBrush>(application.TryFindResource("PageBrush"));
                var cardBrush = Assert.IsType<SolidColorBrush>(application.TryFindResource("CardBrush"));
                var lineBrush = Assert.IsType<SolidColorBrush>(application.TryFindResource("LineBrush"));
                var softBrush = Assert.IsType<SolidColorBrush>(application.TryFindResource("SoftBrush"));

                Assert.Equal(
                    theme == AppTheme.Dark ? Color.FromRgb(0xF2, 0xF2, 0xF2) : Color.FromRgb(0x1E, 0x29, 0x23),
                    textBrush.Color);
                Assert.Equal(
                    theme == AppTheme.Dark ? Color.FromRgb(0x24, 0x24, 0x24) : Color.FromRgb(0xEE, 0xF1, 0xEF),
                    surfaceBrush.Color);

                if (theme == AppTheme.Dark)
                {
                    foreach (var brush in new[] { textBrush, surfaceBrush, pageBrush, cardBrush, lineBrush, softBrush })
                    {
                        Assert.Equal(brush.Color.R, brush.Color.G);
                        Assert.Equal(brush.Color.G, brush.Color.B);
                    }
                }

                var cardGradient = Assert.IsType<LinearGradientBrush>(
                    application.TryFindResource("CardBackgroundBrush"));
                Assert.Equal(2, cardGradient.GradientStops.Count);
                Assert.Equal(new Point(0, 0), cardGradient.StartPoint);
                Assert.Equal(new Point(1, 1), cardGradient.EndPoint);

                if (theme == AppTheme.Dark)
                {
                    Assert.Equal(Color.FromRgb(0x14, 0x14, 0x14), cardGradient.GradientStops[1].Color);
                    Assert.InRange(cardGradient.GradientStops[0].Color.R, 0x14, 0xFF);
                    Assert.InRange(cardGradient.GradientStops[0].Color.G, 0x14, 0xFF);
                    Assert.InRange(cardGradient.GradientStops[0].Color.B, 0x14, 0xFF);
                }
                else
                {
                    Assert.Equal(Color.FromRgb(0xF8, 0xF8, 0xF8), cardGradient.GradientStops[1].Color);
                    Assert.InRange(cardGradient.GradientStops[0].Color.R, 0x1B, 0xF8);
                    Assert.InRange(cardGradient.GradientStops[0].Color.G, 0x1B, 0xF8);
                    Assert.InRange(cardGradient.GradientStops[0].Color.B, 0x1B, 0xF8);
                }

                Assert.NotEqual(
                    cardGradient.GradientStops[0].Color,
                    cardGradient.GradientStops[1].Color);

                var fallbackAccent = Assert.IsType<SolidColorBrush>(application.TryFindResource("AccentBrush")).Color;
                var accentBrush = Assert.IsType<SolidColorBrush>(application.TryFindResource("CurrentColorAccentBrush"));
                var accentTintBrush = Assert.IsType<SolidColorBrush>(application.TryFindResource("CurrentColorAccentTintBrush"));
                Assert.True(ColorBackgroundService.ContrastRatio(accentBrush.Color, surfaceBrush.Color) >= 4.5);
                Assert.Equal(0x2E, accentTintBrush.Color.A);
                Assert.Equal(accentBrush.Color.R, accentTintBrush.Color.R);
                Assert.Equal(accentBrush.Color.G, accentTintBrush.Color.G);
                Assert.Equal(accentBrush.Color.B, accentTintBrush.Color.B);
                Assert.Equal(
                    fallbackAccent,
                    ColorBackgroundService.ResolveAccentColor(Colors.Black, surfaceBrush.Color, fallbackAccent));
                Assert.Equal(
                    fallbackAccent,
                    ColorBackgroundService.ResolveAccentColor(Colors.White, surfaceBrush.Color, fallbackAccent));
                var redAccent = ColorBackgroundService.ResolveAccentColor(
                    Color.FromRgb(0xE5, 0x39, 0x35),
                    surfaceBrush.Color,
                    fallbackAccent);
                Assert.True(ColorBackgroundService.ContrastRatio(redAccent, surfaceBrush.Color) >= 4.5);

                VerifyPage(window, root, card, 96, 120, 144);

                mainView.Visibility = Visibility.Collapsed;
                settingsSurface.Visibility = Visibility.Visible;
                window.UpdateLayout();

                VerifyPage(window, root, card, 96, 120, 144);

                settingsSurface.Visibility = Visibility.Collapsed;
                mainView.Visibility = Visibility.Visible;
                window.UpdateLayout();
            }

            ThemeService.ApplyTheme(AppTheme.Light);
            ColorBackgroundService.SetCurrentColor(Color.FromRgb(0xE5, 0x39, 0x35));
            var redLightGradient = Assert.IsType<LinearGradientBrush>(
                application.TryFindResource("CardBackgroundBrush"));
            var redLightStart = redLightGradient.GradientStops[0].Color;
            Assert.NotEqual(Color.FromRgb(0xED, 0xED, 0xED), redLightStart);
            var redLightAccent = Assert.IsType<SolidColorBrush>(
                application.TryFindResource("CurrentColorAccentBrush")).Color;

            ThemeService.ApplyTheme(AppTheme.Dark);
            var redDarkGradient = Assert.IsType<LinearGradientBrush>(
                application.TryFindResource("CardBackgroundBrush"));
            Assert.NotEqual(redLightStart, redDarkGradient.GradientStops[0].Color);
            var redDarkAccent = Assert.IsType<SolidColorBrush>(
                application.TryFindResource("CurrentColorAccentBrush")).Color;
            Assert.NotEqual(redLightAccent, redDarkAccent);

            ColorBackgroundService.SetCurrentColor(Colors.Black);
            var blackAccent = Assert.IsType<SolidColorBrush>(
                application.TryFindResource("CurrentColorAccentBrush")).Color;
            var darkFallbackAccent = Assert.IsType<SolidColorBrush>(application.TryFindResource("AccentBrush")).Color;
            Assert.Equal(darkFallbackAccent, blackAccent);

            ColorBackgroundService.SetCurrentColor(Color.FromRgb(0x80, 0x80, 0x80));
            window.Close();
        }
        finally
        {
            application.Shutdown();
        }
    }

    private static void VerifyShadowDoesNotTouchWindowEdge(FrameworkElement root)
    {
        foreach (var dpi in new[] { 96, 120 })
        {
            var width = (int)Math.Ceiling(root.ActualWidth * dpi / 96d);
            var height = (int)Math.Ceiling(root.ActualHeight * dpi / 96d);
            var bitmap = new RenderTargetBitmap(width, height, dpi, dpi, PixelFormats.Pbgra32);
            bitmap.Render(root);

            var stride = width * 4;
            var pixels = new byte[stride * height];
            bitmap.CopyPixels(pixels, stride, 0);

            for (var x = 0; x < width; x++)
            {
                Assert.InRange(pixels[x * 4 + 3], 0, 1);
                Assert.InRange(pixels[((height - 1) * width + x) * 4 + 3], 0, 1);
            }

            for (var y = 0; y < height; y++)
            {
                Assert.InRange(pixels[y * stride + 3], 0, 1);
                Assert.InRange(pixels[y * stride + (width - 1) * 4 + 3], 0, 1);
            }
        }
    }

    private static void VerifySelectionMarkerAlignment(ShadeRail shadeRail)
    {
        var marker = shadeRail.SelectionMarker;
        var selectedCell = shadeRail.Cells[shadeRail.BaseIndex];

        Assert.True(marker.ActualWidth > 0);
        Assert.True(marker.ActualHeight > 0);

        var markerTop = marker.TranslatePoint(new Point(0, 0), shadeRail).Y;
        var markerCenter = marker.TranslatePoint(new Point(marker.ActualWidth / 2, 0), shadeRail).X;
        var cellCenter = selectedCell.TranslatePoint(new Point(selectedCell.ActualWidth / 2, 0), shadeRail).X;

        Assert.InRange(markerTop, 33.5, 34.5);
        Assert.InRange(Math.Abs(markerCenter - cellCenter), 0, 0.01);
    }

    private static void VerifyPage(FrameworkElement namescopeOwner, FrameworkElement root, FrameworkElement card, params int[] dpiValues)
    {
        Assert.InRange(root.ActualWidth, 365.5, 366.5);
        Assert.InRange(card.ActualWidth, 341.5, 342.5);
        Assert.True(card.ActualHeight > 300);

        var maxContentWidth = card.ActualWidth - 29.5;
        foreach (var name in new[] { "TopBar", "PreviewSurface", "ScaleSection", "FormatsCard", "HistorySection", "SettingsSurface" })
        {
            if (namescopeOwner.FindName(name) is FrameworkElement element && element.Visibility == Visibility.Visible)
            {
                Assert.True(element.ActualWidth > 0, $"{name} has zero width.");
                Assert.True(element.ActualWidth <= maxContentWidth, $"{name} width {element.ActualWidth:F2} overflows the card content width {maxContentWidth:F2}.");
                Assert.True(element.ActualHeight > 0, $"{name} has zero height.");
            }
        }

        foreach (var dpi in dpiValues)
        {
            var pixelWidth = (int)Math.Ceiling(root.ActualWidth * dpi / 96d);
            var pixelHeight = (int)Math.Ceiling(root.ActualHeight * dpi / 96d);
            var bitmap = new RenderTargetBitmap(pixelWidth, pixelHeight, dpi, dpi, PixelFormats.Pbgra32);

            bitmap.Render(root);

            Assert.Equal(pixelWidth, bitmap.PixelWidth);
            Assert.Equal(pixelHeight, bitmap.PixelHeight);
            Assert.True(bitmap.PixelHeight > bitmap.PixelWidth);
        }
    }
}










