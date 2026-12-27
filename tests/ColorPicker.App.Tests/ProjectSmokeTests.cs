using System.Threading;
using System.Windows;
using System.Windows.Controls;
using ColorPicker.App.Controls;
using ColorPicker.App.Models;
using ColorPicker.App.Services;
using ColorPicker.App.Views;
using System.Windows.Media;
using System.Windows.Shapes;

namespace ColorPicker.App.Tests;

public class ProjectSmokeTests
{
    [Fact]
    public void ApplicationEntry_UsesWpfApplication()
    {
        Assert.True(typeof(Application).IsAssignableFrom(typeof(App)));
    }

    [Fact]
    public void MainWindow_UsesWpfWindow()
    {
        Assert.True(typeof(Window).IsAssignableFrom(typeof(MainWindow)));
    }

    [Fact]
    public void HistoryStrip_SingleColorKeepsElevenSlotLayout()
    {
        Exception? failure = null;
        var thread = new Thread(() =>
        {
            try
            {
                var strip = new HistoryStrip();
                strip.SetHistoryColors([Colors.Black]);

                var grid = Assert.IsType<Grid>(strip.Content);
                Assert.Equal(21, grid.ColumnDefinitions.Count);
                Assert.Equal(11, grid.Children.Count);

                var first = Assert.IsType<Grid>(grid.Children[0]);
                Assert.Equal(0, Grid.GetColumn(first));
                var swatch = Assert.IsType<Border>(first.Children[0]);
                var brush = Assert.IsType<SolidColorBrush>(swatch.Background);
                Assert.Equal(Colors.Black, brush.Color);

                for (var index = 1; index < 11; index++)
                {
                    var placeholder = Assert.IsType<Rectangle>(grid.Children[index]);
                    Assert.Equal(index * 2, Grid.GetColumn(placeholder));
                    Assert.NotNull(placeholder.StrokeDashArray);
                    Assert.NotEmpty(placeholder.StrokeDashArray);
                    Assert.True(placeholder.StrokeThickness > 0);
                }
            }
            catch (Exception exception)
            {
                failure = exception;
            }
        });

        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        Assert.True(thread.Join(TimeSpan.FromSeconds(10)), "History strip verification timed out.");
        Assert.Null(failure);
    }

    [Fact]
    public void HistoryStrip_SelectedColorAddsOuterRing()
    {
        Exception? failure = null;
        var thread = new Thread(() =>
        {
            try
            {
                var strip = new HistoryStrip();
                strip.SetHistoryColors([Colors.Black, Colors.Red], Colors.Red);

                var grid = Assert.IsType<Grid>(strip.Content);
                var unselected = Assert.IsType<Grid>(grid.Children[0]);
                Assert.Single(unselected.Children);

                var selected = Assert.IsType<Grid>(grid.Children[1]);
                Assert.Equal(3, selected.Children.Count);
            }
            catch (Exception exception)
            {
                failure = exception;
            }
        });

        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        Assert.True(thread.Join(TimeSpan.FromSeconds(10)), "History strip selection verification timed out.");
        Assert.Null(failure);
    }

    [Fact]
    public void FormatValueStyle_ResolvesEmbeddedJetBrainsMonoRegular()
    {
        Exception? failure = null;
        var thread = new Thread(() =>
        {
            var app = new App();
            app.InitializeComponent();

            try
            {
                var valuesFont = Assert.IsType<FontFamily>(app.FindResource("ValuesFontFamily"));
                Assert.Contains("JetBrains Mono", valuesFont.Source);

                var style = Assert.IsType<Style>(app.FindResource("FormatValueTextStyle"));
                var fontSetter = style.Setters
                    .OfType<Setter>()
                    .Single(setter => setter.Property == TextBlock.FontFamilyProperty);
                var fontResource = Assert.IsType<DynamicResourceExtension>(fontSetter.Value);
                Assert.Equal("ValuesFontFamily", fontResource.ResourceKey);

                var weightSetter = style.Setters
                    .OfType<Setter>()
                    .Single(setter => setter.Property == TextBlock.FontWeightProperty);
                Assert.Equal(FontWeights.Normal, weightSetter.Value);
                var styleSetter = style.Setters
                    .OfType<Setter>()
                    .Single(setter => setter.Property == TextBlock.FontStyleProperty);
                Assert.Equal(FontStyles.Normal, styleSetter.Value);

                var sizeSetter = style.Setters
                    .OfType<Setter>()
                    .Single(setter => setter.Property == TextBlock.FontSizeProperty);
                Assert.Equal(14d, sizeSetter.Value);
                using var fontStream = Application.GetResourceStream(
                    new Uri("pack://application:,,,/ColorPicker;component/Assets/JetBrainsMono.ttf"))?.Stream;
                Assert.NotNull(fontStream);
                Assert.True(fontStream!.Length > 0);

                using var lucideLicenseStream = Application.GetResourceStream(
                    new Uri("pack://application:,,,/ColorPicker;component/Assets/Lucide-LICENSE.txt"))?.Stream;
                Assert.NotNull(lucideLicenseStream);
                Assert.True(lucideLicenseStream!.Length > 0);

                var copyStyle = Assert.IsType<Style>(app.FindResource("CopyIconButtonStyle"));
                var copyTemplateSetter = copyStyle.Setters
                    .OfType<Setter>()
                    .Single(setter => setter.Property == Control.TemplateProperty);
                var copyTemplate = Assert.IsType<ControlTemplate>(copyTemplateSetter.Value);
                var activeTrigger = copyTemplate.Triggers
                    .OfType<Trigger>()
                    .Single(trigger => trigger.Property == IconButton.IsActiveProperty && Equals(trigger.Value, true));
                var activeBackground = activeTrigger.Setters
                    .OfType<Setter>()
                    .Single(setter => setter.TargetName == "Chrome" && setter.Property == Border.BackgroundProperty);
                Assert.Equal(
                    "CopyButtonHoverBackgroundBrush",
                    Assert.IsType<DynamicResourceExtension>(activeBackground.Value).ResourceKey);
                var activeGlyph = activeTrigger.Setters
                    .OfType<Setter>()
                    .Single(setter => setter.TargetName == "Glyph" && setter.Property == System.Windows.Shapes.Shape.StrokeProperty);
                Assert.Equal(
                    "CopySuccessForegroundBrush",
                    Assert.IsType<DynamicResourceExtension>(activeGlyph.Value).ResourceKey);

                ThemeService.ApplyTheme(AppTheme.Light, persist: false);
                var settingsAccentBefore = Assert.IsType<SolidColorBrush>(
                    app.TryFindResource("SettingsAccentBrush")).Color;
                ColorBackgroundService.SetCurrentColor(Color.FromRgb(0xE5, 0x39, 0x35));
                var settingsAccentAfter = Assert.IsType<SolidColorBrush>(
                    app.TryFindResource("SettingsAccentBrush")).Color;
                var copyAccentAfter = Assert.IsType<SolidColorBrush>(
                    app.TryFindResource("CopyButtonAccentBrush")).Color;
                var dynamicAccent = Assert.IsType<SolidColorBrush>(
                    app.TryFindResource("CurrentColorAccentBrush")).Color;

                Assert.Equal(Color.FromRgb(0x0C, 0x4C, 0x95), settingsAccentBefore);
                Assert.Equal(settingsAccentBefore, settingsAccentAfter);
                Assert.NotEqual(dynamicAccent, settingsAccentAfter);
                Assert.Equal(Color.FromRgb(0x43, 0x43, 0x43), copyAccentAfter);
                Assert.Equal(Color.FromArgb(0xCC, 0xE8, 0xED, 0xE9), Assert.IsType<SolidColorBrush>(app.TryFindResource("CopyButtonHoverBackgroundBrush")).Color);
                Assert.Equal(Color.FromRgb(0x4A, 0xB8, 0x63), Assert.IsType<SolidColorBrush>(app.TryFindResource("CopySuccessForegroundBrush")).Color);
                Assert.Null(app.TryFindResource("CopySuccessBackgroundBrush"));

                ThemeService.ApplyTheme(AppTheme.Dark, persist: false);
                var darkSettingsAccent = Assert.IsType<SolidColorBrush>(
                    app.TryFindResource("SettingsAccentBrush")).Color;
                Assert.Equal(Color.FromRgb(0x53, 0x9E, 0xFF), darkSettingsAccent);
                Assert.Equal(Color.FromRgb(0xF2, 0xF2, 0xF2), Assert.IsType<SolidColorBrush>(app.TryFindResource("CopyButtonAccentBrush")).Color);
                Assert.Equal(Color.FromArgb(0x26, 0xFF, 0xFF, 0xFF), Assert.IsType<SolidColorBrush>(app.TryFindResource("CopyButtonHoverBackgroundBrush")).Color);
                Assert.Equal(Color.FromRgb(0x4A, 0xB8, 0x63), Assert.IsType<SolidColorBrush>(app.TryFindResource("CopySuccessForegroundBrush")).Color);
                Assert.Null(app.TryFindResource("CopySuccessBackgroundBrush"));
                Assert.Equal(
                    Color.FromRgb(0x24, 0x24, 0x24),
                    Assert.IsType<SolidColorBrush>(app.TryFindResource("SettingsBackgroundBrush")).Color);

                ThemeService.ApplyTheme(AppTheme.Light, persist: false);
                Assert.Equal(
                    Color.FromRgb(0xF8, 0xF8, 0xF8),
                    Assert.IsType<SolidColorBrush>(app.TryFindResource("SettingsBackgroundBrush")).Color);

                foreach (var key in new[]
                         {
                             "IconPalette", "IconPaintbrush", "IconKeyboard", "IconRotateCcwClock",
                             "IconMonitorCheck", "IconAppWindowMacMinus", "IconBadgeExclamationPoint",
                             "IconBookType", "IconShare2"
                         })
                {
                    var geometry = Assert.IsAssignableFrom<Geometry>(app.TryFindResource(key));
                    Assert.False(geometry.Bounds.IsEmpty, $"{key} has empty bounds.");
                    Assert.True(geometry.Bounds.Width > 0 && geometry.Bounds.Height > 0, $"{key} has invalid bounds.");
                }

                foreach (var key in new[] { "IconGem", "IconTag", "IconSave", "IconRefreshCw" })
                {
                    var geometry = Assert.IsAssignableFrom<Geometry>(app.TryFindResource(key));
                    Assert.False(geometry.Bounds.IsEmpty, $"{key} has empty bounds.");
                    Assert.True(geometry.Bounds.Width > 0 && geometry.Bounds.Height > 0, $"{key} has invalid bounds.");
                }

                var view = new SettingsView();
                var fontLicenseButton = Assert.IsType<Button>(view.FindName("FontLicenseButton"));
                var lucideLicenseButton = Assert.IsType<Button>(view.FindName("LucideLicenseButton"));
                var linksPanel = Assert.IsType<WrapPanel>(VisualTreeHelper.GetParent(fontLicenseButton));
                Assert.Equal(Orientation.Horizontal, linksPanel.Orientation);
                Assert.Same(linksPanel, VisualTreeHelper.GetParent(lucideLicenseButton));
                Assert.NotNull(view.FindName("ShortcutButton"));
                var capsule = Assert.IsType<Border>(view.FindName("ThemeCapsule"));
                Assert.Equal(new CornerRadius(14), capsule.CornerRadius);
                Assert.Null(view.FindName("ThemeSelection"));
                var systemOption = Assert.IsType<SegmentRadioButton>(view.FindName("SystemThemeOption"));
                var lightOption = Assert.IsType<SegmentRadioButton>(view.FindName("LightThemeOption"));
                var darkOption = Assert.IsType<SegmentRadioButton>(view.FindName("DarkThemeOption"));
                Assert.Equal(new CornerRadius(14, 0, 0, 14), systemOption.CornerRadius);
                Assert.Equal(new CornerRadius(0), lightOption.CornerRadius);
                Assert.Equal(new CornerRadius(0, 14, 14, 0), darkOption.CornerRadius);

                var actionStyle = Assert.IsType<Style>(app.FindResource("ActionButtonStyle"));
                var templateSetter = actionStyle.Setters
                    .OfType<Setter>()
                    .Single(setter => setter.Property == Control.TemplateProperty);
                var template = Assert.IsType<ControlTemplate>(templateSetter.Value);
                var chrome = Assert.IsType<Border>(template.LoadContent());
                Assert.Equal(new CornerRadius(14), chrome.CornerRadius);
            }
            catch (Exception exception)
            {
                failure = exception;
            }
            finally
            {
                app.Shutdown();
            }
        });

        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        Assert.True(thread.Join(TimeSpan.FromSeconds(10)), "Font verification timed out.");
        Assert.Null(failure);
    }
}
