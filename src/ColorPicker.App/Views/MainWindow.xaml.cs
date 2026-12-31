using System.Windows;
using System.Runtime.InteropServices;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using ColorPicker.App.Controls;
using ColorPicker.App.Models;
using ColorPicker.App.Services;

namespace ColorPicker.App;

public partial class MainWindow : Window
{
    private const int GwlStyle = -16;
    private const int WsMinimizeBox = 0x00020000;

    private readonly ColorState _colorState = new();
    private string _colorInputBeforeEdit = "#808080";
    private SettingsWindow? _settingsWindow;
    private bool _isCapturing;
    private bool _isExiting;
    private TrayIconService? _trayIcon;
    private readonly GlobalHotkeyService _globalHotkey = new();
    private IntPtr _windowHandle;
    private readonly Dictionary<IconButton, CancellationTokenSource> _copyFeedbackCancellations = [];

    public MainWindow()
    {
        InitializeComponent();
        _colorState.SetHistory(SettingsStore.Current.History);
        ThemeService.ThemeChanged += OnThemeChanged;
        LanguageService.Instance.LanguageChanged += OnLanguageChanged;
        Closed += OnClosed;
        Closing += OnClosing;
        PreviewKeyDown += OnMainWindowPreviewKeyDown;
        _globalHotkey.Pressed += OnGlobalHotkeyPressed;
        ShortcutService.Changed += OnShortcutChanged;
        SettingsStore.HomeColorFormatsChanged += OnHomeColorFormatsChanged;
        PreviewMouseLeftButtonDown += Window_PreviewMouseLeftButtonDown;
        ShadeRail.SelectionChanged += OnShadeSelectionChanged;
        HistoryStrip.ColorSelected += OnHistoryColorSelected;
        ColorValueInput.GotFocus += OnColorInputGotFocus;
        ColorValueInput.KeyDown += OnColorInputKeyDown;
        ColorValueInput.LostFocus += OnColorInputLostFocus;
        UpdatePinUi();
        UpdateThemeUi();
        RefreshColorState(addToHistory: false);
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        _windowHandle = new WindowInteropHelper(this).Handle;
        EnableTaskbarMinimize();
        ApplyGlobalShortcut();
    }

    private void EnableTaskbarMinimize()
    {
        if (_windowHandle == IntPtr.Zero)
        {
            return;
        }

        var style = GetWindowLongPtr(_windowHandle, GwlStyle).ToInt64();
        SetWindowLongPtr(_windowHandle, GwlStyle, new IntPtr(style | WsMinimizeBox));
    }

    private bool MinimizeToTrayEnabled => SettingsStore.Current.MinimizeToTray;

    private void Window_PreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.LeftButton != MouseButtonState.Pressed)
        {
            return;
        }

        if (!IsWithinColorInput(e.OriginalSource as DependencyObject))
        {
            ClearColorInputFocus();
        }

        if (IsInteractiveSource(e.OriginalSource as DependencyObject))
        {
            return;
        }

        var titleBarBottom = TopBar.TranslatePoint(new Point(0, TopBar.ActualHeight), this).Y;
        if (e.GetPosition(this).Y > titleBarBottom)
        {
            return;
        }

        DragMove();
        e.Handled = true;
    }

    private bool IsWithinColorInput(DependencyObject? source)
    {
        while (source is not null)
        {
            if (ReferenceEquals(source, ColorInputHost))
            {
                return true;
            }

            source = source is Visual
                ? VisualTreeHelper.GetParent(source)
                : LogicalTreeHelper.GetParent(source);
        }

        return false;
    }

    private void ClearColorInputFocus()
    {
        if (!ColorValueInput.IsKeyboardFocusWithin)
        {
            return;
        }

        FocusManager.SetFocusedElement(this, null);
        Keyboard.ClearFocus();
    }

    private static bool IsInteractiveSource(DependencyObject? source)
    {
        while (source is not null)
        {
            if (source is ButtonBase or TextBoxBase)
            {
                return true;
            }

            source = source is Visual
                ? VisualTreeHelper.GetParent(source)
                : LogicalTreeHelper.GetParent(source);
        }

        return false;
    }

    private void OnClosed(object? sender, EventArgs e)
    {
        PersistHistory();
        ThemeService.ThemeChanged -= OnThemeChanged;
        LanguageService.Instance.LanguageChanged -= OnLanguageChanged;
        _globalHotkey.Pressed -= OnGlobalHotkeyPressed;
        ShortcutService.Changed -= OnShortcutChanged;
        SettingsStore.HomeColorFormatsChanged -= OnHomeColorFormatsChanged;
        CloseSettingsWindow(restoreMain: false);
        _globalHotkey.Dispose();
        _trayIcon?.Dispose();
        _trayIcon = null;
    }

    private void OnClosing(object? sender, System.ComponentModel.CancelEventArgs e)
    {
        if (_isExiting ||
            !MinimizeToTrayEnabled ||
            Application.Current is not null && Application.Current.Dispatcher.HasShutdownStarted)
        {
            return;
        }

        e.Cancel = true;
        HideToTray();
    }

    private void HideToTray()
    {
        EnsureTrayIcon();
        if (_trayIcon is null)
        {
            return;
        }

        ShowInTaskbar = false;
        Hide();
        _trayIcon.IsVisible = true;
    }

    internal void StartHiddenToTray()
    {
        new WindowInteropHelper(this).EnsureHandle();
        EnsureTrayIcon();
        if (_trayIcon is null)
        {
            Show();
            return;
        }

        ShowInTaskbar = false;
        _trayIcon.IsVisible = true;
    }

    private void RestoreFromTray()
    {
        if (_trayIcon is not null)
        {
            _trayIcon.IsVisible = false;
        }

        CloseSettingsWindow(restoreMain: false);
        ShowInTaskbar = true;
        Show();
        WindowState = WindowState.Normal;
        Activate();
    }

    internal void ShowFromExternalRequest()
    {
        if (_settingsWindow is not null)
        {
            CloseSettingsWindow(restoreMain: true);
        }
        else if (!IsVisible)
        {
            RestoreFromTray();
        }
        else
        {
            if (WindowState == WindowState.Minimized)
            {
                WindowState = WindowState.Normal;
            }

            ShowInTaskbar = true;
            Activate();
        }

        if (_windowHandle != IntPtr.Zero && !SetForegroundWindow(_windowHandle))
        {
            Activate();
        }
    }

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SetForegroundWindow(IntPtr hWnd);

    [DllImport("user32.dll", EntryPoint = "GetWindowLongPtrW")]
    private static extern IntPtr GetWindowLongPtr(IntPtr hWnd, int nIndex);

    [DllImport("user32.dll", EntryPoint = "SetWindowLongPtrW")]
    private static extern IntPtr SetWindowLongPtr(IntPtr hWnd, int nIndex, IntPtr dwNewLong);

    private void EnsureTrayIcon()
    {
        if (_trayIcon is not null)
        {
            return;
        }

        _trayIcon = new TrayIconService();
        _trayIcon.ShowRequested += OnTrayShowRequested;
        _trayIcon.ExitRequested += OnTrayExitRequested;
    }

    private void OnTrayShowRequested(object? sender, EventArgs e) => RestoreFromTray();

    private void OnTrayExitRequested(object? sender, EventArgs e) => ExitApplication();

    private void ExitApplication()
    {
        _isExiting = true;
        if (_trayIcon is not null)
        {
            _trayIcon.IsVisible = false;
        }

        CloseSettingsWindow(restoreMain: false);
        Close();
        Application.Current.Shutdown();
    }

    private void OnThemeChanged(object? sender, EventArgs e)
    {
        UpdateThemeUi();
    }

    private void OnLanguageChanged(object? sender, EventArgs e)
    {
        UpdateThemeUi();
        UpdatePinUi();
        UpdateFormatRows(_colorState.CurrentColor);
        PageTitle.Text = LanguageService.Instance.Get("AppTitle");
    }

    private void OnHomeColorFormatsChanged(object? sender, EventArgs e)
    {
        ResetCopyFeedback();
        RefreshColorState(addToHistory: false);
    }

    private void ResetCopyFeedback()
    {
        foreach (var cancellation in _copyFeedbackCancellations.Values)
        {
            cancellation.Cancel();
        }

        _copyFeedbackCancellations.Clear();
        foreach (var button in new[] { FormatCopyButton0, FormatCopyButton1, FormatCopyButton2 })
        {
            button.Icon = (Geometry)FindResource("IconCopy");
            button.IsActive = false;
        }
    }

    private void UpdateThemeUi()
    {
        var dark = ThemeService.EffectiveTheme == AppTheme.Dark;
        QuickThemeButton.Icon = (Geometry)FindResource(dark ? "IconSun" : "IconMoon");

        var label = LanguageService.Instance.Get(dark ? "ThemeToLight" : "ThemeToDark");
        AutomationProperties.SetName(QuickThemeButton, label);
    }

    private void OnShortcutChanged(object? sender, EventArgs e) => ApplyGlobalShortcut();

    private void OnGlobalHotkeyPressed(object? sender, EventArgs e)
    {
        if (_isCapturing || _settingsWindow?.IsCapturingShortcut == true)
        {
            return;
        }

        _ = StartScreenCaptureAsync();
    }

    private void ApplyGlobalShortcut()
    {
        if (_windowHandle == IntPtr.Zero)
        {
            return;
        }

        _globalHotkey.Register(_windowHandle, ShortcutService.Load());
    }

    internal void SuspendGlobalShortcut() => _globalHotkey.Unregister();

    internal void ResumeGlobalShortcut() => ApplyGlobalShortcut();

    internal bool IsGlobalShortcutRegistered => _globalHotkey.IsRegistered;

    private void QuickThemeButton_Click(object sender, RoutedEventArgs e) => ThemeService.ToggleLightDark();

    private async void EyedropperButton_Click(object sender, RoutedEventArgs e)
    {
        await StartScreenCaptureAsync();
    }

    private async void OnMainWindowPreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (_isCapturing || _settingsWindow?.IsCapturingShortcut == true || Keyboard.FocusedElement is TextBoxBase)
        {
            return;
        }

        var key = e.Key switch
        {
            Key.System => e.SystemKey,
            Key.ImeProcessed => e.ImeProcessedKey,
            _ => e.Key
        };

        if (!ShortcutService.Load().Matches(key, Keyboard.Modifiers))
        {
            return;
        }

        e.Handled = true;
        await StartScreenCaptureAsync();
    }
    private async Task StartScreenCaptureAsync()
    {
        if (_isCapturing)
        {
            return;
        }

        _isCapturing = true;
        var wasHiddenToTray = _trayIcon is { IsVisible: true } && !IsVisible;
        var originalWindowState = WindowState;
        var originalTopmost = Topmost;
        var originalOpacity = Opacity;
        var settingsWindow = _settingsWindow;
        var originalSettingsOpacity = settingsWindow?.Opacity ?? 1d;
        Color? pickedColor = null;
        Exception? failure = null;

        try
        {
            if (!wasHiddenToTray)
            {
                Topmost = false;
                Opacity = 0;
                if (settingsWindow is not null)
                {
                    settingsWindow.Opacity = 0;
                }

                await Task.Delay(60);
            }

            var monitors = await Task.Run(ScreenCaptureService.CaptureAllMonitors);
            pickedColor = await ScreenCaptureSession.CaptureAsync(monitors);
        }
        catch (Exception exception)
        {
            failure = exception;
        }
        finally
        {
            if (wasHiddenToTray)
            {
                RestoreFromTray();
            }
            else if (settingsWindow is not null && ReferenceEquals(_settingsWindow, settingsWindow))
            {
                Opacity = originalOpacity;
                settingsWindow.Opacity = originalSettingsOpacity;
                settingsWindow.Activate();
            }
            else
            {
                Opacity = originalOpacity;
                if (!IsVisible)
                {
                    Show();
                }

                WindowState = originalWindowState;
                Activate();
            }

            Topmost = originalTopmost;
            _isCapturing = false;
        }

        if (failure is not null)
        {
            MessageBox.Show(
                this,
                LanguageService.Instance.Format("CaptureFailedMessage", failure.Message),
                LanguageService.Instance.Get("AppTitle"),
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
            return;
        }

        if (pickedColor is Color color)
        {
            CloseSettingsWindow(restoreMain: true);
            _colorState.ApplySourceColor(color);
            RefreshColorState(addToHistory: false);
            PersistHistory();
        }
    }
    private void PinButton_Click(object sender, RoutedEventArgs e)
    {
        Topmost = !Topmost;
        UpdatePinUi();
    }

    private void UpdatePinUi()
    {
        PinButton.IsActive = Topmost;
        var label = LanguageService.Instance.Get(Topmost ? "UnpinWindow" : "PinWindow");
        AutomationProperties.SetName(PinButton, label);
    }

    private void SettingsButton_Click(object sender, RoutedEventArgs e) => OpenSettings();

    private void BackButton_Click(object sender, RoutedEventArgs e) => CloseSettingsWindow(restoreMain: true);

    private void MinimizeButton_Click(object sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;

    private void CloseButton_Click(object sender, RoutedEventArgs e) => Close();

    internal void OpenSettings()
    {
        if (_settingsWindow is not null)
        {
            _settingsWindow.Activate();
            return;
        }

        var settings = new SettingsWindow(this);
        settings.ClearHistoryRequested += OnClearHistoryRequested;
        settings.UpdateHistoryCount(_colorState.History.Count);
        settings.SetHistoryColors(_colorState.History);

        var mainWidth = ActualWidth > 0 ? ActualWidth : Width;
        var mainCenter = Left + mainWidth / 2;
        settings.Left = Math.Round(mainCenter - settings.Width / 2);
        settings.Top = Top;
        settings.Topmost = Topmost;

        _settingsWindow = settings;
        FocusManager.SetFocusedElement(this, null);
        Keyboard.ClearFocus();
        settings.Show();
        settings.Activate();
        Hide();
    }

    internal void CloseSettings() => CloseSettingsWindow(restoreMain: true);

    private void CloseSettingsWindow(bool restoreMain)
    {
        var settings = _settingsWindow;
        if (settings is null)
        {
            return;
        }

        _settingsWindow = null;
        settings.ClearHistoryRequested -= OnClearHistoryRequested;
        settings.PrepareForClose();

        if (restoreMain)
        {
            var mainWidth = ActualWidth > 0 ? ActualWidth : Width;
            var settingsCenter = settings.Left + settings.Width / 2;
            Left = Math.Round(settingsCenter - mainWidth / 2);
            Top = settings.Top;
            ShowInTaskbar = true;
            Show();
            if (WindowState != WindowState.Normal)
            {
                WindowState = WindowState.Normal;
            }
        }

        settings.Close();

        if (restoreMain)
        {
            Activate();
        }
    }

    private async void CopyButton_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not IconButton button)
        {
            return;
        }

        var formatKey = button.Tag as string;
        var format = formatKey ?? "HEX";
        var labelKey = ColorFormatter.CopyLabelKey(format);
        var color = _colorState.CurrentColor;
        var text = ColorFormatter.Format(color, format);

        try
        {
            Clipboard.SetText(text);
        }
        catch
        {
            return;
        }

        await ShowCopySuccessAsync(button, labelKey);
    }

    private async Task ShowCopySuccessAsync(IconButton button, string labelKey)
    {
        if (_copyFeedbackCancellations.Remove(button, out var previous))
        {
            previous.Cancel();
        }

        var cancellation = new CancellationTokenSource();
        _copyFeedbackCancellations[button] = cancellation;
        button.Icon = (Geometry)FindResource("IconCheck");
        button.IsActive = true;
        button.SetCurrentValue(
            AutomationProperties.NameProperty,
            LanguageService.Instance.Get("Copied"));

        try
        {
            await Task.Delay(TimeSpan.FromMilliseconds(1200), cancellation.Token);
        }
        catch (OperationCanceledException)
        {
            return;
        }
        finally
        {
            cancellation.Dispose();
        }

        if (_copyFeedbackCancellations.TryGetValue(button, out var current) &&
            ReferenceEquals(current, cancellation))
        {
            _copyFeedbackCancellations.Remove(button);
            button.Icon = (Geometry)FindResource("IconCopy");
            button.IsActive = false;
            button.SetCurrentValue(
                AutomationProperties.NameProperty,
                LanguageService.Instance.Get(labelKey));
        }
    }

    private void OnShadeSelectionChanged(object? sender, int index)
    {
        _colorState.SelectShade(index);
        RefreshColorState(addToHistory: false);
    }

    private void OnHistoryColorSelected(object? sender, int index) => SelectHistoryColor(index);

    private void SelectHistoryColor(int index)
    {
        if (index < 0 || index >= _colorState.History.Count)
        {
            return;
        }

        _colorState.ApplySourceColor(_colorState.History[index]);
        RefreshColorState(addToHistory: false);
        PersistHistory();
    }

    private void OnColorInputGotFocus(object? sender, RoutedEventArgs e)
    {
        ColorInputUnderline.Background = ColorBackgroundService.ContrastRatio(Colors.White, _colorState.CurrentColor) >= 4.5
            ? Brushes.White
            : Brushes.Black;
        ClearColorInputButton.Visibility = Visibility.Visible;
    }


    private void OnColorInputKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
        {
            CommitColorInput();
            e.Handled = true;
            return;
        }

        if (e.Key == Key.Escape)
        {
            ColorValueInput.Text = _colorInputBeforeEdit;
            ColorValueInput.SelectAll();
            e.Handled = true;
        }
    }

    private void OnColorInputLostFocus(object? sender, RoutedEventArgs e)
    {
        ClearColorInputButton.Visibility = Visibility.Collapsed;
        ColorInputUnderline.Background = Brushes.Transparent;
        CommitColorInput();
    }

    private void ClearColorInputButton_Click(object sender, RoutedEventArgs e)
    {
        ColorValueInput.Clear();
        ColorValueInput.Focus();
        ColorValueInput.CaretIndex = 0;
    }

    private void CommitColorInput()
    {
        if (!ColorParser.TryParse(ColorValueInput.Text, out var color))
        {
            ColorValueInput.Text = _colorInputBeforeEdit;
            return;
        }

        if (SameColor(color, _colorState.CurrentColor))
        {
            ColorValueInput.Text = _colorInputBeforeEdit;
            return;
        }

        _colorState.ApplySourceColor(color);
        _colorInputBeforeEdit = ColorFormatter.ToHex(color);
        RefreshColorState(addToHistory: false);
        PersistHistory();
    }

    private static bool SameColor(Color first, Color second) =>
        first.R == second.R && first.G == second.G && first.B == second.B;

    private void OnClearHistoryRequested(object? sender, EventArgs e)
    {
        _colorState.ClearHistory();
        RefreshColorState(addToHistory: false);
        PersistHistory();
    }

    private void PersistHistory()
    {
        try
        {
            SettingsStore.UpdateHistory(_colorState.History);
        }
        catch
        {
        }
    }

    internal static string FormatHistoryCount(int count) =>
        $"{Math.Clamp(count, 0, ColorState.MaxHistoryCount)} / {ColorState.MaxHistoryCount}";

    private void RefreshColorState(bool addToHistory)
    {
        var color = _colorState.CurrentColor;
        if (addToHistory)
        {
            _colorState.AddHistory(color);
        }

        ColorBackgroundService.SetColors(_colorState.BaseColor, color);
        ShadeRail.SetShadeColors(_colorState.ShadeColors, _colorState.BaseShadeIndex);
        ShadeRail.SelectedIndex = _colorState.SelectedShadeIndex;
        HistoryStrip.SetHistoryColors(_colorState.History, color);
        HistoryCountText.Text = FormatHistoryCount(_colorState.History.Count);
        PreviewSurface.Background = new SolidColorBrush(color);

        var hex = ColorFormatter.ToHex(color);
        _colorInputBeforeEdit = hex;
        ColorValueInput.Text = hex;
        UpdateFormatRows(color);
        if (_settingsWindow is not null)
        {
            _settingsWindow.UpdateHistoryCount(_colorState.History.Count);
            _settingsWindow.SetHistoryColors(_colorState.History);
        }
    }

    private void UpdateFormatRows(Color color)
    {
        var formats = ColorFormatCatalog.NormalizeStored(
            SettingsStore.Current.HomeColorFormats,
            SettingsStore.Current.CustomColorFormats);
        var labels = new[] { FormatLabel0, FormatLabel1, FormatLabel2 };
        var values = new[] { FormatValue0, FormatValue1, FormatValue2 };
        var buttons = new[] { FormatCopyButton0, FormatCopyButton1, FormatCopyButton2 };
        for (var index = 0; index < buttons.Length; index++)
        {
            var format = formats[index];
            labels[index].Text = format;
            values[index].Text = ColorFormatter.Format(color, format);
            buttons[index].Tag = format;
            AutomationProperties.SetName(
                buttons[index],
                LanguageService.Instance.Get(ColorFormatter.CopyLabelKey(format)));
        }
    }
}

internal static class AutomationPropertiesExtensions
{
    internal static string? AutomationPropertiesName(this FrameworkElement element) =>
        System.Windows.Automation.AutomationProperties.GetName(element);
}
