using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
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
                double GetFontSize(string styleKey) => (double)Assert.IsType<Style>(app.FindResource(styleKey))
                    .Setters
                    .OfType<Setter>()
                    .Single(setter => setter.Property == TextBlock.FontSizeProperty)
                    .Value;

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

                Assert.Equal(Color.FromRgb(0x15, 0xAC, 0x70), settingsAccentBefore);
                Assert.Equal(settingsAccentBefore, settingsAccentAfter);
                Assert.NotEqual(dynamicAccent, settingsAccentAfter);
                Assert.Equal(Color.FromRgb(0x15, 0xAC, 0x70), copyAccentAfter);
                Assert.Equal(Color.FromArgb(0xCC, 0xE8, 0xED, 0xE9), Assert.IsType<SolidColorBrush>(app.TryFindResource("CopyButtonHoverBackgroundBrush")).Color);
                Assert.Equal(Color.FromRgb(0x4A, 0xB8, 0x63), Assert.IsType<SolidColorBrush>(app.TryFindResource("CopySuccessForegroundBrush")).Color);
                Assert.Null(app.TryFindResource("CopySuccessBackgroundBrush"));

                ThemeService.ApplyTheme(AppTheme.Dark, persist: false);
                var darkSettingsAccent = Assert.IsType<SolidColorBrush>(
                    app.TryFindResource("SettingsAccentBrush")).Color;
                Assert.Equal(Color.FromRgb(0x0D, 0xA8, 0x69), darkSettingsAccent);
                Assert.Equal(Color.FromRgb(0x0D, 0xA8, 0x69), Assert.IsType<SolidColorBrush>(app.TryFindResource("CopyButtonAccentBrush")).Color);
                Assert.Equal(Color.FromArgb(0x26, 0xFF, 0xFF, 0xFF), Assert.IsType<SolidColorBrush>(app.TryFindResource("CopyButtonHoverBackgroundBrush")).Color);
                Assert.Equal(Color.FromRgb(0x4A, 0xB8, 0x63), Assert.IsType<SolidColorBrush>(app.TryFindResource("CopySuccessForegroundBrush")).Color);
                Assert.Null(app.TryFindResource("CopySuccessBackgroundBrush"));
                Assert.Equal(
                    Color.FromRgb(0x1E, 0x1E, 0x1F),
                    Assert.IsType<SolidColorBrush>(app.TryFindResource("SettingsBackgroundBrush")).Color);
                Assert.Equal(
                    Color.FromRgb(0x2F, 0x2F, 0x30),
                    Assert.IsType<SolidColorBrush>(app.TryFindResource("SettingsSidebarBrush")).Color);

                ThemeService.ApplyTheme(AppTheme.Light, persist: false);
                Assert.Equal(
                    Color.FromRgb(0xFA, 0xFA, 0xFA),
                    Assert.IsType<SolidColorBrush>(app.TryFindResource("SettingsBackgroundBrush")).Color);
                Assert.Equal(
                    Color.FromRgb(0xEE, 0xEE, 0xF0),
                    Assert.IsType<SolidColorBrush>(app.TryFindResource("SettingsSidebarBrush")).Color);
                Assert.Equal(
                    Color.FromRgb(0x15, 0xAC, 0x70),
                    Assert.IsType<SolidColorBrush>(app.TryFindResource("SettingsDropdownBadgeBrush")).Color);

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
                var sourceCodeButton = Assert.IsType<Button>(view.FindName("SourceCodeButton"));
                var feedbackButton = Assert.IsType<Button>(view.FindName("FeedbackButton"));
                var linksPanel = Assert.IsType<WrapPanel>(VisualTreeHelper.GetParent(fontLicenseButton));
                Assert.Equal(Orientation.Horizontal, linksPanel.Orientation);
                Assert.Same(linksPanel, VisualTreeHelper.GetParent(lucideLicenseButton));
                Assert.Same(linksPanel, VisualTreeHelper.GetParent(sourceCodeButton));
                Assert.Same(linksPanel, VisualTreeHelper.GetParent(feedbackButton));
                Assert.NotNull(view.FindName("ShortcutButton"));
                Assert.IsType<ComboBox>(view.FindName("ThemeComboBox"));
                Assert.IsType<ComboBox>(view.FindName("LanguageComboBox"));
                Assert.IsType<ComboBox>(view.FindName("AccentColorComboBox"));
                Assert.IsType<CheckBox>(view.FindName("StartupToggle"));
                Assert.IsType<CheckBox>(view.FindName("SilentStartupToggle"));
                Assert.IsType<CheckBox>(view.FindName("TrayToggle"));

                var generalNav = Assert.IsType<RadioButton>(view.FindName("GeneralNavItem"));
                var shortcutsNav = Assert.IsType<RadioButton>(view.FindName("ShortcutsNavItem"));
                var dataStorageNav = Assert.IsType<RadioButton>(view.FindName("DataStorageNavItem"));
                var aboutNav = Assert.IsType<RadioButton>(view.FindName("AboutNavItem"));
                var generalPage = Assert.IsType<ScrollViewer>(view.FindName("GeneralPage"));
                var shortcutsPage = Assert.IsType<ScrollViewer>(view.FindName("ShortcutsPage"));
                var dataStoragePage = Assert.IsType<ScrollViewer>(view.FindName("DataStoragePage"));
                var aboutPage = Assert.IsType<Grid>(view.FindName("AboutPage"));
                var settingsTitleIcon = Assert.IsType<Path>(view.FindName("SettingsTitleIcon"));
                Assert.Same(app.FindResource("IconSettings"), settingsTitleIcon.Data);
                Assert.IsType<TextBlock>(view.FindName("SettingsTitleText"));
                var generalNavIcon = Assert.IsType<Path>(view.FindName("GeneralNavIcon"));
                Assert.Same(app.FindResource("IconMonitor"), generalNavIcon.Data);
                Assert.True(generalNav.IsChecked);
                Assert.Equal(Visibility.Visible, generalPage.Visibility);
                Assert.Equal(Visibility.Collapsed, shortcutsPage.Visibility);
                Assert.Equal(Visibility.Collapsed, dataStoragePage.Visibility);
                Assert.Equal(Visibility.Collapsed, aboutPage.Visibility);
                Assert.Equal(ScrollBarVisibility.Auto, generalPage.VerticalScrollBarVisibility);
                Assert.Same(app.FindResource("SettingsScrollViewerStyle"), generalPage.Style);
                Assert.Same(app.FindResource("SettingsScrollViewerStyle"), shortcutsPage.Style);
                Assert.Same(app.FindResource("SettingsScrollViewerStyle"), dataStoragePage.Style);
                var scrollBarStyle = Assert.IsType<Style>(app.FindResource("SettingsScrollBarStyle"));
                Assert.Equal(
                    8d,
                    scrollBarStyle.Setters
                        .OfType<Setter>()
                        .Single(setter => setter.Property == FrameworkElement.WidthProperty)
                        .Value);
                var generalPanel = Assert.IsType<StackPanel>(generalPage.Content);
                var generalRows = generalPanel.Children.OfType<Grid>().ToArray();
                Assert.Equal(6, generalRows.Length);
                Assert.All(generalRows, row => Assert.Equal(48d, row.MinHeight));

                shortcutsNav.IsChecked = true;
                Assert.False(generalNav.IsChecked);
                Assert.True(shortcutsNav.IsChecked);
                Assert.Equal(Visibility.Collapsed, generalPage.Visibility);
                Assert.Equal(Visibility.Visible, shortcutsPage.Visibility);
                Assert.Equal(Visibility.Collapsed, dataStoragePage.Visibility);
                Assert.Equal(Visibility.Collapsed, aboutPage.Visibility);
                var shortcutsPanel = Assert.IsType<StackPanel>(shortcutsPage.Content);
                var shortcutRow = Assert.IsType<Grid>(shortcutsPanel.Children[0]);
                var shortcutButton = Assert.IsType<Button>(shortcutRow.Children.OfType<Button>().Single());
                Assert.Same(view.FindName("ShortcutButton"), shortcutButton);

                dataStorageNav.IsChecked = true;
                Assert.False(generalNav.IsChecked);
                Assert.False(shortcutsNav.IsChecked);
                Assert.True(dataStorageNav.IsChecked);
                Assert.Equal(Visibility.Collapsed, generalPage.Visibility);
                Assert.Equal(Visibility.Collapsed, shortcutsPage.Visibility);
                Assert.Equal(Visibility.Visible, dataStoragePage.Visibility);
                Assert.Equal(Visibility.Collapsed, aboutPage.Visibility);
                var storagePanel = Assert.IsType<StackPanel>(dataStoragePage.Content);
                var historyRow = Assert.IsType<Grid>(storagePanel.Children[0]);
                Assert.Contains(
                    historyRow.Children.OfType<StackPanel>().Single().Children.OfType<TextBlock>(),
                    text => text.Name == "HistoryCountText");
                Assert.Single(historyRow.Children.OfType<Button>());
                Assert.Equal(48d, historyRow.MinHeight);
                Assert.Equal(4, storagePanel.Children.Count);
                var homeFormatsSection = Assert.IsType<Grid>(storagePanel.Children[2]);
                Assert.Same(view.FindName("HomeFormatsSection"), homeFormatsSection);
                Assert.Equal(48d, homeFormatsSection.MinHeight);
                var homeFormatsText = Assert.IsType<StackPanel>(homeFormatsSection.Children[0]);
                var homeFormatsTitle = Assert.IsType<TextBlock>(homeFormatsText.Children[0]);
                Assert.Same(view.FindName("HomeFormatsTitle"), homeFormatsTitle);
                Assert.Same(app.FindResource("SettingsLabelTextStyle"), homeFormatsTitle.Style);
                var formatHint = Assert.IsType<TextBlock>(homeFormatsText.Children[1]);
                Assert.Same(view.FindName("FormatHintText"), formatHint);
                var formatsCard = Assert.IsType<Border>(storagePanel.Children[3]);
                Assert.Same(view.FindName("HomeFormatsCard"), formatsCard);
                var formatsCardPanel = Assert.IsType<StackPanel>(formatsCard.Child);
                var homeFormatsHeader = Assert.IsType<Grid>(formatsCardPanel.Children[0]);
                Assert.Same(view.FindName("HomeFormatsHeader"), homeFormatsHeader);
                Assert.Same(view.FindName("HomeFormatsDivider"), formatsCardPanel.Children[1]);
                Assert.Same(view.FindName("FormatChipsPanel"), formatsCardPanel.Children[2]);
                Assert.Same(view.FindName("FormatValidationText"), formatsCardPanel.Children[3]);

                var homeFormatsCount = Assert.IsType<TextBlock>(view.FindName("HomeFormatsCountText"));
                Assert.Equal(0, Grid.GetColumn(homeFormatsCount));
                var formatButtonsPanel = Assert.IsType<StackPanel>(Assert.Single(homeFormatsHeader.Children.OfType<StackPanel>()));
                Assert.Equal(1, Grid.GetColumn(formatButtonsPanel));

                var resetFormatsButton = Assert.IsType<Button>(view.FindName("ResetFormatsButton"));
                Assert.Same(app.FindResource("SettingsCompactButtonStyle"), resetFormatsButton.Style);
                Assert.IsType<string>(resetFormatsButton.Content);
                Assert.Null(view.FindName("ResetFormatsIcon"));
                var saveFormatsButton = Assert.IsType<Button>(view.FindName("SaveFormatsButton"));
                Assert.Same(app.FindResource("SettingsCompactPrimaryButtonStyle"), saveFormatsButton.Style);
                Assert.IsType<string>(saveFormatsButton.Content);
                Assert.Null(view.FindName("SaveFormatsIcon"));
                var hintRuns = formatHint.Inlines.OfType<Run>().ToArray();
                Assert.Equal(2, hintRuns.Length);
                Assert.All(hintRuns, run =>
                {
                    Assert.Equal(DependencyProperty.UnsetValue, run.ReadLocalValue(TextElement.ForegroundProperty));
                    Assert.Equal(FontWeights.Normal, run.FontWeight);
                });

                aboutNav.IsChecked = true;
                Assert.True(aboutNav.IsChecked);
                Assert.Equal(Visibility.Collapsed, generalPage.Visibility);
                Assert.Equal(Visibility.Collapsed, shortcutsPage.Visibility);
                Assert.Equal(Visibility.Collapsed, dataStoragePage.Visibility);
                Assert.Equal(Visibility.Visible, aboutPage.Visibility);

                generalNav.IsChecked = true;
                Assert.True(generalNav.IsChecked);
                Assert.Equal(Visibility.Visible, generalPage.Visibility);
                Assert.Equal(Visibility.Collapsed, shortcutsPage.Visibility);
                Assert.Equal(Visibility.Collapsed, dataStoragePage.Visibility);
                Assert.Equal(Visibility.Collapsed, aboutPage.Visibility);

                Assert.Equal(13d, GetFontSize("SettingsLabelTextStyle"));
                Assert.Equal(12d, GetFontSize("SettingsPageTitleTextStyle"));
                Assert.Equal(11d, GetFontSize("SettingsRowHintTextStyle"));
                Assert.Equal(11d, GetFontSize("SettingsDetailTextStyle"));
                Assert.Equal(13.5d, GetFontSize("SettingsNavItemStyle"));
                double GetStyleHeight(string styleKey) => (double)Assert.IsType<Style>(app.FindResource(styleKey))
                    .Setters
                    .OfType<Setter>()
                    .Single(setter => setter.Property == FrameworkElement.HeightProperty)
                    .Value;
                Assert.Equal(26d, GetStyleHeight("LanguageComboBoxStyle"));
                Assert.Equal(28d, GetStyleHeight("ActionButtonStyle"));
                Assert.Equal(28d, GetStyleHeight("SettingsSecondaryButtonStyle"));
                Assert.Equal(28d, GetStyleHeight("SettingsPrimaryButtonStyle"));
                Assert.Equal(22d, GetStyleHeight("SettingsCompactButtonStyle"));
                Assert.Equal(22d, GetStyleHeight("SettingsCompactPrimaryButtonStyle"));
                Assert.Equal(20d, GetStyleHeight("ToggleSwitchStyle"));

                var primaryButtonStyle = Assert.IsType<Style>(app.FindResource("SettingsPrimaryButtonStyle"));
                Assert.Equal(
                    "SettingsAccentBrush",
                    Assert.IsType<DynamicResourceExtension>(
                        primaryButtonStyle.Setters
                            .OfType<Setter>()
                            .Single(setter => setter.Property == Control.BackgroundProperty)
                            .Value).ResourceKey);
                Assert.Equal(
                    "SettingsAccentForegroundBrush",
                    Assert.IsType<DynamicResourceExtension>(
                        primaryButtonStyle.Setters
                            .OfType<Setter>()
                            .Single(setter => setter.Property == Control.ForegroundProperty)
                            .Value).ResourceKey);

                var pageTitleStyle = Assert.IsType<Style>(app.FindResource("SettingsPageTitleTextStyle"));
                Assert.Equal(
                    FontWeights.Bold,
                    pageTitleStyle.Setters
                        .OfType<Setter>()
                        .Single(setter => setter.Property == TextBlock.FontWeightProperty)
                        .Value);
                var groupTitleStyle = Assert.IsType<Style>(app.FindResource("SettingsGroupTitleTextStyle"));
                Assert.Same(pageTitleStyle, groupTitleStyle.BasedOn);
                Assert.Equal(
                    "SettingsAccentTextBrush",
                    Assert.IsType<DynamicResourceExtension>(
                        groupTitleStyle.Setters
                            .OfType<Setter>()
                            .Single(setter => setter.Property == TextBlock.ForegroundProperty)
                            .Value).ResourceKey);

                var groupHeaderStyle = Assert.IsType<Style>(app.FindResource("SettingsGroupHeaderStyle"));
                Assert.Equal(
                    Colors.Transparent,
                    Assert.IsType<SolidColorBrush>(
                        groupHeaderStyle.Setters
                            .OfType<Setter>()
                            .Single(setter => setter.Property == Border.BackgroundProperty)
                            .Value).Color);
                var groupAccentBarStyle = Assert.IsType<Style>(app.FindResource("SettingsGroupAccentBarStyle"));
                Assert.Equal(
                    "SettingsAccentBrush",
                    Assert.IsType<DynamicResourceExtension>(
                        groupAccentBarStyle.Setters
                            .OfType<Setter>()
                            .Single(setter => setter.Property == Border.BackgroundProperty)
                            .Value).ResourceKey);
                var navStyle = Assert.IsType<Style>(app.FindResource("SettingsNavItemStyle"));
                var navTemplate = Assert.IsType<ControlTemplate>(
                    navStyle.Setters
                        .OfType<Setter>()
                        .Single(setter => setter.Property == Control.TemplateProperty)
                        .Value);
                var navChrome = Assert.IsType<Border>(navTemplate.LoadContent());
                Assert.Equal(new CornerRadius(0), navChrome.CornerRadius);
                Assert.All(
                    AccentColorCatalog.Available(isDark: false),
                    accent =>
                    {
                        var accentColor = AccentColorCatalog.GetColor(accent, isDark: false);
                        var settingsBackground = Color.FromRgb(0xFA, 0xFA, 0xFA);
                        Assert.True(
                            AccentColorCatalog.ContrastRatio(accentColor, settingsBackground) >= 2.5,
                            $"{accent.Id} light accent contrast is too low.");
                        Assert.Equal(accentColor, AccentColorCatalog.ResolveTextColor(accentColor, settingsBackground));
                    });
                ThemeService.ApplyTheme(AppTheme.Light, persist: false);
                Assert.Equal(
                    Color.FromRgb(0x15, 0xAC, 0x70),
                    Assert.IsType<SolidColorBrush>(app.TryFindResource("SettingsAccentBrush")).Color);
                Assert.Equal(
                    Color.FromRgb(0xCA, 0xCC, 0xCE),
                    Assert.IsType<SolidColorBrush>(app.TryFindResource("CopyIconBrush")).Color);
                Assert.Equal(
                    Color.FromRgb(0x15, 0xAC, 0x70),
                    Assert.IsType<SolidColorBrush>(app.TryFindResource("CopyButtonAccentBrush")).Color);
                Assert.DoesNotContain(AccentColorCatalog.All, accent => accent.Id == "neon-lime");
                Assert.Same(AccentColorCatalog.Default, AccentColorCatalog.Resolve("neon-lime"));

                ThemeService.ApplyTheme(AppTheme.Dark, persist: false);
                Assert.Equal(
                    Color.FromRgb(0x0D, 0xA8, 0x69),
                    Assert.IsType<SolidColorBrush>(app.TryFindResource("SettingsAccentBrush")).Color);
                var compactPrimaryStyle = Assert.IsType<Style>(app.FindResource("SettingsCompactPrimaryButtonStyle"));
                Assert.Equal(
                    "SettingsAccentBrush",
                    Assert.IsType<DynamicResourceExtension>(
                        compactPrimaryStyle.Setters
                            .OfType<Setter>()
                            .Single(setter => setter.Property == Control.BackgroundProperty)
                            .Value).ResourceKey);
                Assert.Equal(
                    "SettingsAccentForegroundBrush",
                    Assert.IsType<DynamicResourceExtension>(
                        compactPrimaryStyle.Setters
                            .OfType<Setter>()
                            .Single(setter => setter.Property == Control.ForegroundProperty)
                            .Value).ResourceKey);
                Assert.Equal(
                    Color.FromRgb(0x74, 0x7C, 0x77),
                    Assert.IsType<SolidColorBrush>(app.TryFindResource("CopyIconBrush")).Color);
                Assert.Equal(
                    Color.FromRgb(0x0D, 0xA8, 0x69),
                    Assert.IsType<SolidColorBrush>(app.TryFindResource("CopyButtonAccentBrush")).Color);
                ThemeService.ApplyAccentColor(AccentColorCatalog.Default, persist: false);
                ThemeService.ApplyTheme(AppTheme.Light, persist: false);
                var closeRequested = 0;
                var minimizeRequested = 0;
                view.CloseRequested += (_, _) => closeRequested++;
                view.MinimizeRequested += (_, _) => minimizeRequested++;
                Assert.IsAssignableFrom<Button>(view.FindName("SettingsCloseButton"))
                    .RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                Assert.Equal(1, closeRequested);
                Assert.IsAssignableFrom<Button>(view.FindName("SettingsMinimizeButton"))
                    .RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                Assert.Equal(1, minimizeRequested);
                Assert.Null(view.FindName("BackToPickerButton"));
                var settingsTitleBar = Assert.IsType<Border>(view.FindName("SettingsTitleBar"));
                Assert.IsType<Grid>(settingsTitleBar.Child);

                var actionStyle = Assert.IsType<Style>(app.FindResource("ActionButtonStyle"));
                var templateSetter = actionStyle.Setters
                    .OfType<Setter>()
                    .Single(setter => setter.Property == Control.TemplateProperty);
                var template = Assert.IsType<ControlTemplate>(templateSetter.Value);
                var chrome = Assert.IsType<Border>(template.LoadContent());
                Assert.Equal(new CornerRadius(6), chrome.CornerRadius);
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
