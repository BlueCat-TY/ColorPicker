using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;

namespace ColorPicker.App;

public partial class SettingsWindow : Window
{
    private const double CardInset = 12;
    private const double CardCornerRadius = 12;
    private const int GwlStyle = -16;
    private const int WsMinimizeBox = 0x00020000;

    private readonly MainWindow _mainWindow;
    private bool _closing;

    public event EventHandler? ClearHistoryRequested;

    internal bool IsCapturingShortcut => SettingsPanel.IsCapturingShortcut;

    public SettingsWindow(MainWindow mainWindow)
    {
        _mainWindow = mainWindow;
        InitializeComponent();
        SettingsClip.Clip = new RectangleGeometry(
            new Rect(0, 0, Width - CardInset * 2, Height - CardInset * 2),
            CardCornerRadius,
            CardCornerRadius);
        SettingsPanel.CloseRequested += OnCloseRequested;
        SettingsPanel.MinimizeRequested += OnMinimizeRequested;
        SettingsPanel.ClearHistoryRequested += OnClearHistoryRequested;
        Loaded += OnLoaded;
        Closing += OnWindowClosing;
    }

    internal void PrepareForClose() => _closing = true;

    internal void UpdateHistoryCount(int count) => SettingsPanel.UpdateHistoryCount(count);

    internal void SetHistoryColors(IReadOnlyList<Color> colors) =>
        SettingsPanel.SetHistoryColors(colors);

    internal void SuspendGlobalShortcut() => _mainWindow.SuspendGlobalShortcut();

    internal void ResumeGlobalShortcut() => _mainWindow.ResumeGlobalShortcut();

    internal bool IsGlobalShortcutRegistered => _mainWindow.IsGlobalShortcutRegistered;

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        var handle = new WindowInteropHelper(this).Handle;
        if (handle == IntPtr.Zero)
        {
            return;
        }

        var style = GetWindowLongPtr(handle, GwlStyle).ToInt64();
        SetWindowLongPtr(handle, GwlStyle, new IntPtr(style | WsMinimizeBox));
    }

    private void OnLoaded(object sender, RoutedEventArgs e) => SettingsPanel.HandleShown();

    private void OnClearHistoryRequested(object? sender, EventArgs e) =>
        ClearHistoryRequested?.Invoke(this, EventArgs.Empty);

    private void OnCloseRequested(object? sender, EventArgs e) => _mainWindow.CloseSettings();

    private void OnMinimizeRequested(object? sender, EventArgs e) =>
        WindowState = WindowState.Minimized;

    private void OnWindowClosing(object? sender, CancelEventArgs e)
    {
        if (_closing)
        {
            return;
        }

        e.Cancel = true;
        _mainWindow.CloseSettings();
    }

    [DllImport("user32.dll", EntryPoint = "GetWindowLongPtrW")]
    private static extern IntPtr GetWindowLongPtr(IntPtr hWnd, int nIndex);

    [DllImport("user32.dll", EntryPoint = "SetWindowLongPtrW")]
    private static extern IntPtr SetWindowLongPtr(IntPtr hWnd, int nIndex, IntPtr dwNewLong);
}
