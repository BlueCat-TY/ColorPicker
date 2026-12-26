using System.IO;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using ColorPicker.App.Models;
using ColorPicker.App.Services;

namespace ColorPicker.App.Views;

public partial class SettingsView : UserControl
{
    private bool _updatingThemeSelection;
    private bool _updatingLanguageSelection;
    private bool _refreshingLanguageOptions;
    private bool _updatingStartup;
    private bool _updatingTray;
    private bool _isCapturingShortcut;
    private int _historyCount;

    public event EventHandler? ClearHistoryRequested;

    internal bool IsCapturingShortcut => _isCapturingShortcut;

    public SettingsView()
    {
        InitializeComponent();
        VersionText.Text = LanguageService.Instance.Format("VersionFormat", GetDisplayVersion());
        Loaded += OnLoaded;
        Unloaded += OnUnloaded;
        IsVisibleChanged += OnSettingsVisibilityChanged;
        PreviewKeyDown += OnSettingsPreviewKeyDown;
        PreviewMouseDown += OnSettingsPreviewMouseDown;
        ShortcutButton.LostKeyboardFocus += ShortcutButton_LostKeyboardFocus;
        SizeChanged += (_, _) => UpdateThemeSelectionTransform();
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        ThemeService.ThemeChanged += OnThemeChanged;
        LanguageService.Instance.LanguageChanged += OnLanguageChanged;
        UpdateThemeSelection();
        RefreshLanguageOptions();
        ApplyLanguageTexts();
        UpdateStartupSelection();
        UpdateTraySelection();
        UpdateShortcutDisplay();
    }

    private void OnUnloaded(object sender, RoutedEventArgs e)
    {
        ThemeService.ThemeChanged -= OnThemeChanged;
        LanguageService.Instance.LanguageChanged -= OnLanguageChanged;
        CancelShortcutCapture();
    }

    private void OnThemeChanged(object? sender, EventArgs e)
    {
        UpdateThemeSelection();
    }

    private void OnLanguageChanged(object? sender, EventArgs e)
    {
        RefreshLanguageOptions();
        ApplyLanguageTexts();
        if (_isCapturingShortcut)
        {
            ShortcutButton.Content = "…";
            ShortcutButton.ToolTip = LanguageService.Instance.Get("ShortcutCapturePrompt");
        }
        else
        {
            UpdateShortcutDisplay();
        }
    }

    private void ApplyLanguageTexts()
    {
        VersionText.Text = LanguageService.Instance.Format("VersionFormat", GetDisplayVersion());
        UpdateHistoryCount(_historyCount);
    }

    private void LanguageComboBox_DropDownOpened(object? sender, EventArgs e)
    {
        RefreshLanguageOptions();
    }

    private void LanguageComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_updatingLanguageSelection)
        {
            return;
        }

        if (LanguageComboBox.SelectedItem is LanguageService.LanguageOption option)
        {
            SettingsStore.UpdateLanguage(option.Code);
            LanguageService.Instance.SetLanguage(option.Code);
        }
    }

    private void RefreshLanguageOptions()
    {
        if (_refreshingLanguageOptions)
        {
            return;
        }

        _refreshingLanguageOptions = true;
        try
        {
            LanguageService.Instance.Refresh();
            _updatingLanguageSelection = true;
            try
            {
                LanguageComboBox.DisplayMemberPath = nameof(LanguageService.LanguageOption.DisplayName);
                LanguageComboBox.SelectedValuePath = nameof(LanguageService.LanguageOption.Code);
                LanguageComboBox.ItemsSource = LanguageService.Instance.AvailableLanguages;
                LanguageComboBox.SelectedValue = LanguageService.Instance.CurrentLanguageCode;
            }
            finally
            {
                _updatingLanguageSelection = false;
            }
        }
        finally
        {
            _refreshingLanguageOptions = false;
        }
    }

    private void ThemeOption_Checked(object sender, RoutedEventArgs e)
    {
        if (_updatingThemeSelection)
        {
            return;
        }

        if (sender is FrameworkElement { Tag: string tag } &&
            Enum.TryParse<AppTheme>(tag, ignoreCase: true, out var theme))
        {
            ThemeService.ApplyTheme(theme);
        }
    }

    private void UpdateThemeSelectionTransform()
    {
        var index = ThemeService.CurrentMode switch
        {
            AppTheme.System => 0,
            AppTheme.Light => 1,
            AppTheme.Dark => 2,
            _ => 0
        };

        var options = new[] { SystemThemeOption, LightThemeOption, DarkThemeOption };
        var widths = new double[options.Length];
        for (var i = 0; i < options.Length; i++)
        {
            widths[i] = options[i].ActualWidth > 0
                ? options[i].ActualWidth
                : options[i].DesiredSize.Width;
        }

        var selectedWidth = widths[index] > 0 ? widths[index] : 76d;
        var target = 0d;
        for (var i = 0; i < index; i++)
        {
            target += widths[i] > 0 ? widths[i] : 72d;
        }

        ThemeSelection.Width = selectedWidth;
        var animation = new DoubleAnimation(target, TimeSpan.FromMilliseconds(220))
        {
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
        };
        ThemeSelectionTranslate.BeginAnimation(TranslateTransform.XProperty, animation);
    }

    private void UpdateThemeSelection()
    {
        _updatingThemeSelection = true;
        try
        {
            SystemThemeOption.IsChecked = ThemeService.CurrentMode == AppTheme.System;
            LightThemeOption.IsChecked = ThemeService.CurrentMode == AppTheme.Light;
            DarkThemeOption.IsChecked = ThemeService.CurrentMode == AppTheme.Dark;
        }
        finally
        {
            _updatingThemeSelection = false;
            UpdateThemeSelectionTransform();
        }
    }

    public void UpdateHistoryCount(int count)
    {
        _historyCount = count;
        HistoryCountText.Text = LanguageService.Instance.Format("HistoryCountFormat", count);
    }

    private void ClearHistoryButton_Click(object sender, RoutedEventArgs e)
    {
        ClearHistoryRequested?.Invoke(this, EventArgs.Empty);
    }

    private void UpdateStartupSelection()
    {
        _updatingStartup = true;
        try
        {
            StartupToggle.IsChecked = StartupService.IsEnabled();
        }
        catch
        {
            StartupToggle.IsChecked = false;
        }
        finally
        {
            _updatingStartup = false;
        }
    }

    private void StartupToggle_Changed(object sender, RoutedEventArgs e)
    {
        if (_updatingStartup)
        {
            return;
        }

        var enabled = StartupToggle.IsChecked == true;
        try
        {
            StartupService.SetEnabled(enabled);
        }
        catch
        {
            _updatingStartup = true;
            try
            {
                StartupToggle.IsChecked = !enabled;
            }
            finally
            {
                _updatingStartup = false;
            }
        }
    }

    private void UpdateTraySelection()
    {
        _updatingTray = true;
        try
        {
            TrayToggle.IsChecked = SettingsStore.Current.MinimizeToTray;
        }
        finally
        {
            _updatingTray = false;
        }
    }

    private void TrayToggle_Changed(object sender, RoutedEventArgs e)
    {
        if (_updatingTray)
        {
            return;
        }

        var enabled = TrayToggle.IsChecked == true;
        try
        {
            SettingsStore.UpdateMinimizeToTray(enabled);
        }
        catch
        {
            _updatingTray = true;
            try
            {
                TrayToggle.IsChecked = !enabled;
            }
            finally
            {
                _updatingTray = false;
            }
        }
    }

    private void ShortcutButton_Click(object sender, RoutedEventArgs e)
    {
        if (_isCapturingShortcut)
        {
            CancelShortcutCapture();
            return;
        }

        BeginShortcutCapture();
    }

    private void BeginShortcutCapture()
    {
        _isCapturingShortcut = true;
        ShortcutButton.Content = "…";
        ShortcutButton.ToolTip = LanguageService.Instance.Get("ShortcutCapturePrompt");
        (Window.GetWindow(this) as MainWindow)?.SuspendGlobalShortcut();
        ShortcutButton.Focus();
        Keyboard.Focus(ShortcutButton);
    }

    private void CancelShortcutCapture()
    {
        if (!_isCapturingShortcut)
        {
            return;
        }

        _isCapturingShortcut = false;
        UpdateShortcutDisplay();
        ResumeGlobalShortcut();
    }

    private void ResumeGlobalShortcut()
    {
        (Window.GetWindow(this) as MainWindow)?.ResumeGlobalShortcut();
    }

    private void UpdateShortcutDisplay()
    {
        var display = ShortcutService.Load().DisplayText;
        ShortcutButton.Content = display;
        var registered = (Window.GetWindow(this) as MainWindow)?.IsGlobalShortcutRegistered ?? true;
        ShortcutButton.ToolTip = registered
            ? LanguageService.Instance.Get("ShortcutClickGlobal")
            : LanguageService.Instance.Get("ShortcutOccupied");
    }

    private void OnSettingsPreviewMouseDown(object sender, MouseButtonEventArgs e)
    {
        if (_isCapturingShortcut &&
            !IsWithinShortcutButton(e.OriginalSource as DependencyObject))
        {
            CancelShortcutCapture();
        }
    }

    private void OnSettingsPreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (!_isCapturingShortcut)
        {
            return;
        }

        var key = e.Key switch
        {
            Key.System => e.SystemKey,
            Key.ImeProcessed => e.ImeProcessedKey,
            _ => e.Key
        };

        if (key == Key.Escape)
        {
            CancelShortcutCapture();
            e.Handled = true;
            return;
        }

        if (key == Key.None ||
            key is Key.ImeProcessed or Key.DeadCharProcessed ||
            ShortcutGesture.IsModifierKey(key))
        {
            e.Handled = true;
            return;
        }

        try
        {
            var gesture = new ShortcutGesture(key, Keyboard.Modifiers);
            if (!gesture.IsGlobalSafe)
            {
                ShortcutButton.Content = LanguageService.Instance.Get("ShortcutNeedsCombo");
                ShortcutButton.ToolTip = LanguageService.Instance.Get("ShortcutNeedsComboTooltip");
                e.Handled = true;
                return;
            }

            ShortcutService.Save(gesture);
            _isCapturingShortcut = false;
            UpdateShortcutDisplay();
            ResumeGlobalShortcut();
        }
        catch
        {
            _isCapturingShortcut = false;
            UpdateShortcutDisplay();
            ShortcutButton.ToolTip = LanguageService.Instance.Get("ShortcutSaveFailed");
            ResumeGlobalShortcut();
        }

        e.Handled = true;
    }

    private void ShortcutButton_LostKeyboardFocus(object sender, KeyboardFocusChangedEventArgs e)
    {
        if (_isCapturingShortcut && !ShortcutButton.IsMouseOver)
        {
            CancelShortcutCapture();
        }
    }

    private void OnSettingsVisibilityChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        if (e.NewValue is false)
        {
            CancelShortcutCapture();
        }
    }

    private bool IsWithinShortcutButton(DependencyObject? source)
    {
        while (source is not null)
        {
            if (ReferenceEquals(source, ShortcutButton))
            {
                return true;
            }

            source = source is Visual
                ? VisualTreeHelper.GetParent(source)
                : LogicalTreeHelper.GetParent(source);
        }

        return false;
    }

    private void FontLicenseButton_Click(object sender, RoutedEventArgs e) =>
        ShowLicenseDialog(
            LanguageService.Instance.Get("FontLicenseDialogTitle"),
            "Assets/JETBRAINS-MONO-OFL.txt",
            LanguageService.Instance.Get("FontLicenseMissing"));

    private void LucideLicenseButton_Click(object sender, RoutedEventArgs e) =>
        ShowLicenseDialog(
            LanguageService.Instance.Get("IconLicenseDialogTitle"),
            "Assets/Lucide-LICENSE.txt",
            LanguageService.Instance.Get("IconLicenseMissing"));

    private void ShowLicenseDialog(string title, string resourcePath, string missingMessage)
    {
        var text = LoadLicenseText(resourcePath, missingMessage);
        var window = new Window
        {
            Title = title,
            Width = 620,
            Height = 520,
            MinWidth = 420,
            MinHeight = 320,
            ShowInTaskbar = false,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            Owner = Window.GetWindow(this),
            FontFamily = FontFamily,
            Background = FindResource("SettingsBackgroundBrush") as Brush ?? Brushes.White,
            Foreground = FindResource("TextBrush") as Brush ?? Brushes.Black
        };
        TextOptions.SetTextFormattingMode(window, TextFormattingMode.Ideal);
        TextOptions.SetTextRenderingMode(window, TextRenderingMode.ClearType);
        RenderOptions.SetClearTypeHint(window, ClearTypeHint.Enabled);

        var scroll = new ScrollViewer
        {
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
            Padding = new Thickness(18)
        };
        var textBox = new TextBox
        {
            Text = text,
            IsReadOnly = true,
            AcceptsReturn = true,
            TextWrapping = TextWrapping.Wrap,
            BorderThickness = new Thickness(0),
            Background = Brushes.Transparent,
            Foreground = window.Foreground,
            FontFamily = FontFamily,
            FontSize = 12,
            Padding = new Thickness(0)
        };
        scroll.Content = textBox;
        window.Content = scroll;
        window.ShowDialog();
    }

    private static string LoadLicenseText(string resourcePath, string missingMessage)
    {
        var resourceUri = $"pack://application:,,,/ColorPicker;component/{resourcePath}";
        var info = Application.GetResourceStream(new Uri(resourceUri));
        if (info is null)
        {
            return missingMessage;
        }

        using var reader = new StreamReader(info.Stream);
        return reader.ReadToEnd();
    }
    private static string GetDisplayVersion()
    {
        var assembly = typeof(App).Assembly;
        var informationalVersion = assembly
            .GetCustomAttribute<AssemblyInformationalVersionAttribute>()?
            .InformationalVersion;

        if (!string.IsNullOrWhiteSpace(informationalVersion))
        {
            return informationalVersion.Split('+', 2)[0];
        }

        var version = assembly.GetName().Version;
        return version is null ? "1.0.0" : version.ToString(3);
    }
}
