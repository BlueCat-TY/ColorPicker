using System.Globalization;
using System.IO;
using System.Diagnostics;
using System.Reflection;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using ColorPicker.App.Controls;
using ColorPicker.App.Models;
using ColorPicker.App.Services;

namespace ColorPicker.App.Views;

public partial class SettingsView : UserControl
{
    private const double MinCustomFormatInputWidth = 72;
    private const double MaxCustomFormatInputWidth = 220;
    private const string RepositoryUrl = "https://github.com/BlueCat-TY/ColorPicker";
    private const string ReleasesLatestUrl = RepositoryUrl + "/releases/latest";
    private const string HelpUrl = RepositoryUrl + "#readme";
    private const string FeedbackUrl = RepositoryUrl + "/issues";

    private bool _updatingThemeSelection;
    private bool _updatingAccentSelection;
    private bool _updatingLanguageSelection;
    private bool _refreshingLanguageOptions;
    private bool _updatingStartup;
    private bool _updatingSilentStartup;
    private bool _updatingTray;
    private bool _updatingNavigation;
    private bool _isCapturingShortcut;
    private SettingsSection _activeSection = SettingsSection.General;
    private int _historyCount;
    private readonly Dictionary<string, ToggleButton> _formatChips =
        new(StringComparer.OrdinalIgnoreCase);
    private readonly TextBox _customFormatInput;
    private readonly TextBlock _customFormatPlaceholder;
    private readonly IconButton _customFormatClearButton;
    private readonly Grid _customFormatInputHost;
    private bool _updatingFormatChips;
    private CancellationTokenSource? _saveFeedbackCancellation;
    private string? _formatMessageKey;
    private object[] _formatMessageArgs = [];

    public event EventHandler? ClearHistoryRequested;

    public event EventHandler? CloseRequested;

    public event EventHandler? MinimizeRequested;

    internal bool IsCapturingShortcut => _isCapturingShortcut;

    public SettingsView()
    {
        InitializeComponent();
        _customFormatInput = new TextBox
        {
            Style = (Style)FindResource("FormatAddInputStyle"),
            MaxLength = ColorFormatCatalog.MaxCustomFormatLength
        };
        AutomationProperties.SetName(_customFormatInput, LanguageService.Instance.Get("AddFormatLabel"));
        _customFormatInput.KeyDown += CustomFormatInput_KeyDown;
        _customFormatInput.TextChanged += CustomFormatInput_TextChanged;
        _customFormatInput.GotKeyboardFocus += CustomFormatInput_GotKeyboardFocus;
        _customFormatInput.LostKeyboardFocus += CustomFormatInput_LostKeyboardFocus;

        _customFormatPlaceholder = new TextBlock
        {
            Text = LanguageService.Instance.Get("AddFormatPlaceholder"),
            FontSize = 10.5,
            Opacity = 0.55,
            Margin = new Thickness(11, 0, 0, 0),
            VerticalAlignment = VerticalAlignment.Center,
            IsHitTestVisible = false
        };
        _customFormatPlaceholder.SetResourceReference(TextBlock.ForegroundProperty, "SettingsMutedBrush");

        _customFormatClearButton = new IconButton
        {
            Icon = (Geometry)FindResource("IconX"),
            Style = (Style)FindResource("ChipRemoveButtonStyle"),
            Width = 12,
            Height = 12,
            IconSize = 7,
            HorizontalAlignment = HorizontalAlignment.Right,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(0, 0, 4, 0),
            Visibility = Visibility.Collapsed,
            Focusable = false
        };
        AutomationProperties.SetName(
            _customFormatClearButton,
            LanguageService.Instance.Get("ClearFormatInput"));
        _customFormatClearButton.Click += CustomFormatClearButton_Click;

        _customFormatInputHost = new Grid
        {
            Width = MinCustomFormatInputWidth,
            Height = 22,
            Margin = new Thickness(0, 0, 6, 6),
            VerticalAlignment = VerticalAlignment.Top
        };
        _customFormatInputHost.Children.Add(_customFormatInput);
        _customFormatInputHost.Children.Add(_customFormatPlaceholder);
        _customFormatInputHost.Children.Add(_customFormatClearButton);

        RebuildFormatChips();
        ShowSection(SettingsSection.General);
        VersionText.Text = GetDisplayVersion();
        Loaded += OnLoaded;
        Unloaded += OnUnloaded;
        IsVisibleChanged += OnSettingsVisibilityChanged;
        PreviewKeyDown += OnSettingsPreviewKeyDown;
        PreviewMouseDown += OnSettingsPreviewMouseDown;
        ShortcutButton.LostKeyboardFocus += ShortcutButton_LostKeyboardFocus;
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        ThemeService.ThemeChanged += OnThemeChanged;
        LanguageService.Instance.LanguageChanged += OnLanguageChanged;
        RefreshThemeOptions();
        RefreshAccentOptions();
        RefreshLanguageOptions();
        ApplyLanguageTexts();
        UpdateStartupSelection();
        UpdateSilentStartupSelection();
        UpdateTraySelection();
        UpdateShortcutDisplay();
        LoadFormatSelection();
        ShowSection(_activeSection);
    }

    private void OnUnloaded(object sender, RoutedEventArgs e)
    {
        ThemeService.ThemeChanged -= OnThemeChanged;
        LanguageService.Instance.LanguageChanged -= OnLanguageChanged;
        CancelShortcutCapture();
        CancelSaveFeedback();
    }

    private void OnThemeChanged(object? sender, EventArgs e)
    {
        UpdateThemeSelection();
        RefreshAccentOptions();
    }

    private void OnLanguageChanged(object? sender, EventArgs e)
    {
        RefreshThemeOptions();
        RefreshAccentOptions();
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
        VersionText.Text = GetDisplayVersion();
        UpdateHistoryCount(_historyCount);
        UpdateHomeFormatsCount();
        _customFormatPlaceholder.Text = LanguageService.Instance.Get("AddFormatPlaceholder");
        AutomationProperties.SetName(_customFormatInput, LanguageService.Instance.Get("AddFormatLabel"));
        AutomationProperties.SetName(
            _customFormatClearButton,
            LanguageService.Instance.Get("ClearFormatInput"));
        if (FormatValidationText.Visibility == Visibility.Visible && _formatMessageKey is not null)
        {
            FormatValidationText.Text = FormatMessage(_formatMessageKey, _formatMessageArgs);
        }
    }

    private static string FormatMessage(string key, object[] args) =>
        args.Length == 0
            ? LanguageService.Instance.Get(key)
            : LanguageService.Instance.Format(key, args);

    private void ShowFormatMessage(string key, params object[] args)
    {
        _formatMessageKey = key;
        _formatMessageArgs = args;
        FormatValidationText.Text = FormatMessage(key, args);
        FormatValidationText.Visibility = Visibility.Visible;
    }

    private void HideFormatMessage()
    {
        _formatMessageKey = null;
        _formatMessageArgs = [];
        FormatValidationText.Visibility = Visibility.Collapsed;
    }

    private void RebuildFormatChips()
    {
        var checkedFormats = new HashSet<string>(
            _formatChips
                .Where(pair => pair.Value.IsChecked == true)
                .Select(pair => pair.Key),
            StringComparer.OrdinalIgnoreCase);
        _formatChips.Clear();
        FormatChipsPanel.Children.Clear();

        foreach (var format in ColorFormatCatalog.All)
        {
            var chip = CreateFormatChip(format, isCustom: false);
            chip.IsChecked = checkedFormats.Contains(format);
            FormatChipsPanel.Children.Add(chip);
        }

        foreach (var format in SettingsStore.Current.CustomColorFormats)
        {
            var chip = CreateFormatChip(format, isCustom: true);
            chip.IsChecked = checkedFormats.Contains(format);
            FormatChipsPanel.Children.Add(chip);
        }

        FormatChipsPanel.Children.Add(_customFormatInputHost);
        UpdateFormatChipStates();
    }

    private ToggleButton CreateFormatChip(string format, bool isCustom)
    {
        var chip = new ToggleButton
        {
            Tag = format,
            Style = (Style)FindResource("FormatChipStyle"),
            Margin = new Thickness(0, 0, 6, 6)
        };
        AutomationProperties.SetName(chip, format);

        if (!isCustom)
        {
            chip.Content = format;
        }
        else
        {
            chip.Padding = new Thickness(9, 0, 5, 0);
            var content = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                VerticalAlignment = VerticalAlignment.Center
            };
            content.Children.Add(new TextBlock
            {
                Text = format,
                VerticalAlignment = VerticalAlignment.Center
            });
            var removeButton = new IconButton
            {
                Icon = (Geometry)FindResource("IconX"),
                Style = (Style)FindResource("ChipRemoveButtonStyle"),
                Tag = format,
                Margin = new Thickness(3, 0, 0, 0)
            };
            AutomationProperties.SetName(
                removeButton,
                LanguageService.Instance.Format("CustomFormatRemoveFormat", format));
            removeButton.Click += RemoveCustomFormat_Click;
            content.Children.Add(removeButton);
            chip.Content = content;
        }

        chip.Click += FormatChip_Click;
        _formatChips[format] = chip;
        return chip;
    }

    private void CustomFormatInput_TextChanged(object sender, TextChangedEventArgs e)
    {
        if (_customFormatInput.Text.Length > ColorFormatCatalog.MaxCustomFormatLength)
        {
            var caretIndex = _customFormatInput.CaretIndex;
            _customFormatInput.Text = _customFormatInput.Text[..ColorFormatCatalog.MaxCustomFormatLength];
            _customFormatInput.CaretIndex = Math.Min(
                caretIndex,
                ColorFormatCatalog.MaxCustomFormatLength);
        }

        UpdateCustomFormatInputVisuals();
    }

    private void CustomFormatInput_GotKeyboardFocus(object sender, KeyboardFocusChangedEventArgs e)
    {
        _customFormatInput.CaretIndex = 0;
        UpdateCustomFormatInputVisuals();
    }

    private void CustomFormatInput_LostKeyboardFocus(object sender, KeyboardFocusChangedEventArgs e)
    {
        if (ReferenceEquals(e.NewFocus, ResetFormatsButton))
        {
            UpdateCustomFormatInputVisuals();
            return;
        }

        TryValidateCustomFormatInput();
        UpdateCustomFormatInputVisuals();
    }

    private void CustomFormatClearButton_Click(object sender, RoutedEventArgs e)
    {
        _customFormatInput.Clear();
        _customFormatInput.Focus();
        Keyboard.Focus(_customFormatInput);
    }

    private void TryValidateCustomFormatInput()
    {
        var name = _customFormatInput.Text.Trim();
        if (name.Length == 0)
        {
            ClearCustomFormatInputMessage();
            return;
        }

        if (!ColorFormatCatalog.TryResolveKnownFormat(name, out _))
        {
            ShowFormatMessage("CustomFormatInvalid");
            _customFormatInput.Clear();
            return;
        }

        ClearCustomFormatInputMessage();
    }

    private void ClearCustomFormatInputMessage()
    {
        if (_formatMessageKey is "CustomFormatInvalid" or "CustomFormatExists")
        {
            HideFormatMessage();
        }
    }

    private void UpdateCustomFormatInputVisuals()
    {
        var hasText = _customFormatInput.Text.Length > 0;
        _customFormatPlaceholder.Visibility = hasText || _customFormatInput.IsKeyboardFocused
            ? Visibility.Collapsed
            : Visibility.Visible;
        _customFormatClearButton.Visibility = hasText
            ? Visibility.Visible
            : Visibility.Collapsed;

        var textWidth = 0d;
        if (hasText)
        {
            var typeface = new Typeface(
                _customFormatInput.FontFamily,
                _customFormatInput.FontStyle,
                _customFormatInput.FontWeight,
                _customFormatInput.FontStretch);
            var formatted = new FormattedText(
                _customFormatInput.Text,
                CultureInfo.CurrentCulture,
                FlowDirection.LeftToRight,
                typeface,
                _customFormatInput.FontSize,
                Brushes.Black,
                VisualTreeHelper.GetDpi(this).PixelsPerDip);
            textWidth = formatted.WidthIncludingTrailingWhitespace;
        }

        _customFormatInputHost.Width = Math.Clamp(
            textWidth + 36d,
            MinCustomFormatInputWidth,
            MaxCustomFormatInputWidth);
    }

    private void CustomFormatInput_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
        {
            TryAddCustomFormat();
            e.Handled = true;
        }
        else if (e.Key == Key.Escape)
        {
            _customFormatInput.Clear();
            e.Handled = true;
        }
    }

    private void TryAddCustomFormat()
    {
        var name = _customFormatInput.Text.Trim();
        if (name.Length == 0)
        {
            return;
        }

        if (!ColorFormatCatalog.TryResolveKnownFormat(name, out var canonical))
        {
            ShowFormatMessage("CustomFormatInvalid");
            _customFormatInput.Clear();
            return;
        }

        if (ColorFormatCatalog.IsBuiltIn(canonical) ||
            SettingsStore.Current.CustomColorFormats.Any(
                existing => string.Equals(existing, canonical, StringComparison.OrdinalIgnoreCase)))
        {
            ShowFormatMessage("CustomFormatExists");
            _customFormatInput.Clear();
            return;
        }

        try
        {
            SettingsStore.AddCustomColorFormat(canonical);
        }
        catch
        {
            _customFormatInput.Clear();
            return;
        }

        _customFormatInput.Clear();
        HideFormatMessage();
        RebuildFormatChips();
        _customFormatInput.Focus();
        Keyboard.Focus(_customFormatInput);
    }

    private void RemoveCustomFormat_Click(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { Tag: string format })
        {
            var wasSaved = SettingsStore.Current.HomeColorFormats.Any(
                existing => string.Equals(existing, format, StringComparison.OrdinalIgnoreCase));
            SettingsStore.RemoveCustomColorFormat(format);
            RebuildFormatChips();
            if (wasSaved)
            {
                LoadFormatSelection();
            }
        }

        e.Handled = true;
    }

    private void LoadFormatSelection()
    {
        var selected = new HashSet<string>(
            ColorFormatCatalog.NormalizeStored(
                SettingsStore.Current.HomeColorFormats,
                SettingsStore.Current.CustomColorFormats),
            StringComparer.OrdinalIgnoreCase);
        _updatingFormatChips = true;
        try
        {
            foreach (var (format, chip) in _formatChips)
            {
                chip.IsChecked = selected.Contains(format);
            }
        }
        finally
        {
            _updatingFormatChips = false;
        }

        HideFormatMessage();
        UpdateFormatChipStates();
        _customFormatInput.Clear();
        ClearCustomFormatInputFocus();
    }

    private void FormatChip_Click(object sender, RoutedEventArgs e)
    {
        if (_updatingFormatChips)
        {
            return;
        }

        HideFormatMessage();
        UpdateFormatChipStates();
    }

    private void UpdateFormatChipStates()
    {
        var count = _formatChips.Values.Count(chip => chip.IsChecked == true);
        var limitReached = count >= ColorFormatCatalog.RequiredCount;
        foreach (var chip in _formatChips.Values)
        {
            chip.IsEnabled = chip.IsChecked == true || !limitReached;
        }

        UpdateHomeFormatsCount(count);
    }

    private void UpdateHomeFormatsCount()
    {
        var count = _formatChips.Values.Count(chip => chip.IsChecked == true);
        UpdateHomeFormatsCount(count);
    }

    private void UpdateHomeFormatsCount(int count)
    {
        HomeFormatsCountText.Text = LanguageService.Instance.Format(
            "HomeFormatsCountFormat",
            count,
            ColorFormatCatalog.RequiredCount);
    }

    private async void SaveFormatsButton_Click(object sender, RoutedEventArgs e)
    {
        var selected = ColorFormatCatalog.InCatalogOrder(
            _formatChips.Values
                .Where(chip => chip.IsChecked == true)
                .Select(chip => (string)chip.Tag),
            SettingsStore.Current.CustomColorFormats);
        if (selected.Count != ColorFormatCatalog.RequiredCount)
        {
            ShowFormatMessage("HomeFormatsRequired");
            return;
        }

        try
        {
            SettingsStore.UpdateHomeColorFormats(selected);
        }
        catch
        {
            return;
        }

        HideFormatMessage();
        await ShowFormatSavedFeedbackAsync();
    }

    private async Task ShowFormatSavedFeedbackAsync()
    {
        _saveFeedbackCancellation?.Cancel();
        _saveFeedbackCancellation?.Dispose();
        var cancellation = new CancellationTokenSource();
        _saveFeedbackCancellation = cancellation;
        SaveFormatsButton.SetResourceReference(Control.BackgroundProperty, "SettingsAccentButtonHoverBrush");

        try
        {
            await Task.Delay(TimeSpan.FromMilliseconds(1200), cancellation.Token);
        }
        catch (OperationCanceledException)
        {
            cancellation.Dispose();
            return;
        }

        if (ReferenceEquals(_saveFeedbackCancellation, cancellation))
        {
            _saveFeedbackCancellation = null;
            cancellation.Dispose();
            SaveFormatsButton.ClearValue(Control.BackgroundProperty);
        }
    }

    private void CancelSaveFeedback()
    {
        _saveFeedbackCancellation?.Cancel();
        _saveFeedbackCancellation?.Dispose();
        _saveFeedbackCancellation = null;
        SaveFormatsButton.ClearValue(Control.BackgroundProperty);
    }

    private void ResetFormatsButton_Click(object sender, RoutedEventArgs e)
    {
        var defaults = new HashSet<string>(
            ColorFormatCatalog.Defaults,
            StringComparer.OrdinalIgnoreCase);
        _updatingFormatChips = true;
        try
        {
            foreach (var (format, chip) in _formatChips)
            {
                chip.IsChecked = defaults.Contains(format);
            }
        }
        finally
        {
            _updatingFormatChips = false;
        }

        HideFormatMessage();
        UpdateFormatChipStates();
        _customFormatInput.Clear();
        ResetFormatsButton.Focus();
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

    private void RefreshThemeOptions()
    {
        _updatingThemeSelection = true;
        try
        {
            var choices = new[]
            {
                new ThemeOption(AppTheme.System, LanguageService.Instance.Get("FollowSystem")),
                new ThemeOption(AppTheme.Light, LanguageService.Instance.Get("LightThemeModeLabel")),
                new ThemeOption(AppTheme.Dark, LanguageService.Instance.Get("DarkThemeModeLabel"))
            };
            ThemeComboBox.DisplayMemberPath = nameof(ThemeOption.Label);
            ThemeComboBox.ItemsSource = choices;
            ThemeComboBox.SelectedItem = choices.First(choice => choice.Mode == ThemeService.CurrentMode);
        }
        finally
        {
            _updatingThemeSelection = false;
        }
    }

    private void ThemeComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_updatingThemeSelection)
        {
            return;
        }

        if (ThemeComboBox.SelectedItem is ThemeOption option)
        {
            ThemeService.ApplyTheme(option.Mode);
        }
    }

    private void RefreshAccentOptions()
    {
        _updatingAccentSelection = true;
        try
        {
            var isDark = ThemeService.EffectiveTheme == AppTheme.Dark;
            var activeAccent = AccentColorCatalog.ResolveForTheme(ThemeService.CurrentAccent, isDark);
            var choices = AccentColorCatalog.Available(isDark)
                .Select(accent => new AccentOption(accent, LanguageService.Instance.Get(accent.NameKey)))
                .ToArray();
            AccentColorComboBox.DisplayMemberPath = nameof(AccentOption.Label);
            AccentColorComboBox.ItemsSource = choices;
            AccentColorComboBox.SelectedItem = choices.First(
                choice => string.Equals(choice.Accent.Id, activeAccent.Id, StringComparison.OrdinalIgnoreCase));
        }
        finally
        {
            _updatingAccentSelection = false;
        }
    }

    private void UpdateAccentSelection()
    {
        RefreshAccentOptions();
    }

    private void AccentColorComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_updatingAccentSelection)
        {
            return;
        }

        if (AccentColorComboBox.SelectedItem is AccentOption option)
        {
            ThemeService.ApplyAccentColor(option.Accent);
        }
    }
    private void UpdateThemeSelection()
    {
        if (ThemeComboBox.ItemsSource is not IEnumerable<ThemeOption> options)
        {
            RefreshThemeOptions();
            return;
        }

        _updatingThemeSelection = true;
        try
        {
            ThemeComboBox.SelectedItem = options.First(choice => choice.Mode == ThemeService.CurrentMode);
        }
        finally
        {
            _updatingThemeSelection = false;
        }
    }

    public void UpdateHistoryCount(int count)
    {
        _historyCount = count;
        HistoryCountText.Text = LanguageService.Instance.Format("HistoryCountFormat", count);
    }

    public void SetHistoryColors(IReadOnlyList<Color> colors) =>
        SettingsHistoryStrip.SetHistoryColors(colors);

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

    private void UpdateSilentStartupSelection()
    {
        _updatingSilentStartup = true;
        try
        {
            SilentStartupToggle.IsChecked = SettingsStore.Current.SilentStartup;
        }
        finally
        {
            _updatingSilentStartup = false;
        }
    }

    private void SilentStartupToggle_Changed(object sender, RoutedEventArgs e)
    {
        if (_updatingSilentStartup)
        {
            return;
        }

        var enabled = SilentStartupToggle.IsChecked == true;
        try
        {
            SettingsStore.UpdateSilentStartup(enabled);
        }
        catch
        {
            _updatingSilentStartup = true;
            try
            {
                SilentStartupToggle.IsChecked = !enabled;
            }
            finally
            {
                _updatingSilentStartup = false;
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
        (Window.GetWindow(this) as SettingsWindow)?.SuspendGlobalShortcut();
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
        (Window.GetWindow(this) as SettingsWindow)?.ResumeGlobalShortcut();
    }

    private void UpdateShortcutDisplay()
    {
        var display = ShortcutService.Load().DisplayText;
        ShortcutButton.Content = display;
        var registered = (Window.GetWindow(this) as SettingsWindow)?.IsGlobalShortcutRegistered ?? true;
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

        ClearCustomFormatInputFocusIfOutside(e.OriginalSource as DependencyObject);
    }

    internal void ClearCustomFormatInputFocusIfOutside(DependencyObject? source)
    {
        if (_customFormatInput.IsKeyboardFocused &&
            !IsWithinCustomFormatInput(source) &&
            !IsWithinResetFormatsButton(source))
        {
            ClearCustomFormatInputFocus();
        }
    }

    private void ClearCustomFormatInputFocus()
    {
        FocusManager.SetFocusedElement(FocusManager.GetFocusScope(_customFormatInput), null);
        Keyboard.ClearFocus();
    }

    private bool IsWithinCustomFormatInput(DependencyObject? source) =>
        IsWithinElement(source, _customFormatInputHost);

    private bool IsWithinResetFormatsButton(DependencyObject? source) =>
        IsWithinElement(source, ResetFormatsButton);

    private static bool IsWithinElement(DependencyObject? source, DependencyObject target)
    {
        while (source is not null)
        {
            if (ReferenceEquals(source, target))
            {
                return true;
            }

            source = source is Visual
                ? VisualTreeHelper.GetParent(source)
                : LogicalTreeHelper.GetParent(source);
        }

        return false;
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
            HandleHidden();
        }
        else if (e.NewValue is true)
        {
            HandleShown();
        }
    }

    internal void HandleShown()
    {
        UpdateStartupSelection();
        UpdateSilentStartupSelection();
        UpdateTraySelection();
        LoadFormatSelection();
    }

    internal void HandleHidden()
    {
        CancelShortcutCapture();
        _customFormatInput.Clear();
        ClearCustomFormatInputFocus();
    }

    private bool IsWithinShortcutButton(DependencyObject? source) =>
        IsWithinElement(source, ShortcutButton);

    private void NavItem_Checked(object sender, RoutedEventArgs e)
    {
        if (_updatingNavigation)
        {
            return;
        }

        if (sender is FrameworkElement { Tag: string tag } &&
            Enum.TryParse<SettingsSection>(tag, ignoreCase: true, out var section))
        {
            ShowSection(section);
        }
    }

    private void ShowSection(SettingsSection section)
    {
        if (_activeSection != section)
        {
            CancelShortcutCapture();
            ClearCustomFormatInputFocus();
        }

        _activeSection = section;
        _updatingNavigation = true;
        try
        {
            GeneralNavItem.IsChecked = section == SettingsSection.General;
            ShortcutsNavItem.IsChecked = section == SettingsSection.Shortcuts;
            DataStorageNavItem.IsChecked = section == SettingsSection.DataStorage;
            AboutNavItem.IsChecked = section == SettingsSection.About;
        }
        finally
        {
            _updatingNavigation = false;
        }

        GeneralPage.Visibility = section == SettingsSection.General ? Visibility.Visible : Visibility.Collapsed;
        ShortcutsPage.Visibility = section == SettingsSection.Shortcuts ? Visibility.Visible : Visibility.Collapsed;
        DataStoragePage.Visibility = section == SettingsSection.DataStorage ? Visibility.Visible : Visibility.Collapsed;
        AboutPage.Visibility = section == SettingsSection.About ? Visibility.Visible : Visibility.Collapsed;
    }

    private void SettingsCloseButton_Click(object sender, RoutedEventArgs e) =>
        CloseRequested?.Invoke(this, EventArgs.Empty);

    private void SettingsMinimizeButton_Click(object sender, RoutedEventArgs e) =>
        MinimizeRequested?.Invoke(this, EventArgs.Empty);

    private void SettingsTitleBar_PreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.LeftButton != MouseButtonState.Pressed ||
            IsInteractiveSource(e.OriginalSource as DependencyObject) ||
            Window.GetWindow(this) is null)
        {
            return;
        }

        try
        {
            Window.GetWindow(this)?.DragMove();
            e.Handled = true;
        }
        catch (InvalidOperationException)
        {
        }
    }

    private static bool IsInteractiveSource(DependencyObject? source)
    {
        while (source is not null)
        {
            if (source is ButtonBase or TextBoxBase or ComboBox or ComboBoxItem or ScrollBar or Thumb)
            {
                return true;
            }

            source = source is Visual
                ? VisualTreeHelper.GetParent(source)
                : LogicalTreeHelper.GetParent(source);
        }

        return false;
    }

    private void CheckUpdatesButton_Click(object sender, RoutedEventArgs e) =>
        OpenExternalUrl(ReleasesLatestUrl);

    private void ViewHelpButton_Click(object sender, RoutedEventArgs e) =>
        OpenExternalUrl(HelpUrl);

    private void SourceCodeButton_Click(object sender, RoutedEventArgs e) =>
        OpenExternalUrl(RepositoryUrl);

    private void FeedbackButton_Click(object sender, RoutedEventArgs e) =>
        OpenExternalUrl(FeedbackUrl);

    private static void OpenExternalUrl(string url)
    {
        try
        {
            Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
        }
        catch
        {
        }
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
    private enum SettingsSection
    {
        General,
        Shortcuts,
        DataStorage,
        About
    }

    private sealed record ThemeOption(AppTheme Mode, string Label)
    {
        public override string ToString() => Label;
    }

    private sealed record AccentOption(AccentColor Accent, string Label)
    {
        public override string ToString() => Label;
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
        return version is null ? "1.0.3" : version.ToString(3);
    }
}
