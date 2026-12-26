using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace ColorPicker.App.Services;

public sealed class TrayIconService : IDisposable
{
    private const string IconResourceUri = "pack://application:,,,/ColorPicker;component/Assets/ColorPicker.ico";

    private readonly NotifyIcon _notifyIcon;
    private readonly ToolStripMenuItem _showItem;
    private readonly ToolStripMenuItem _exitItem;
    private readonly MemoryStream? _iconStream;
    private bool _disposed;

    public event EventHandler? ShowRequested;
    public event EventHandler? ExitRequested;

    public TrayIconService()
    {
        _showItem = new ToolStripMenuItem(LanguageService.Instance.Get("TrayShow"), null, OnShowClicked);
        _exitItem = new ToolStripMenuItem(LanguageService.Instance.Get("TrayExit"), null, OnExitClicked);

        var menu = new ContextMenuStrip();
        menu.Items.Add(_showItem);
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add(_exitItem);

        var icon = LoadIcon(out _iconStream);
        _notifyIcon = new NotifyIcon
        {
            Text = LanguageService.Instance.Get("AppTitle"),
            Icon = icon,
            Visible = false,
            ContextMenuStrip = menu
        };
        _notifyIcon.DoubleClick += OnNotifyIconDoubleClick;
        LanguageService.Instance.LanguageChanged += OnLanguageChanged;
    }

    private void OnLanguageChanged(object? sender, EventArgs e)
    {
        _showItem.Text = LanguageService.Instance.Get("TrayShow");
        _exitItem.Text = LanguageService.Instance.Get("TrayExit");
        _notifyIcon.Text = LanguageService.Instance.Get("AppTitle");
    }

    public bool IsVisible
    {
        get => _notifyIcon.Visible;
        set => _notifyIcon.Visible = value;
    }

    public void ShowBalloonTip(string title, string text) =>
        _notifyIcon.ShowBalloonTip(3000, title, text, ToolTipIcon.Info);

    private void OnNotifyIconDoubleClick(object? sender, EventArgs e) =>
        ShowRequested?.Invoke(this, EventArgs.Empty);

    private void OnShowClicked(object? sender, EventArgs e) =>
        ShowRequested?.Invoke(this, EventArgs.Empty);

    private void OnExitClicked(object? sender, EventArgs e) =>
        ExitRequested?.Invoke(this, EventArgs.Empty);

    private static Icon LoadIcon(out MemoryStream? iconStream)
    {
        iconStream = null;
        try
        {
            var info = System.Windows.Application.GetResourceStream(new Uri(IconResourceUri));
            if (info is not null)
            {
                using var stream = info.Stream;
                var buffer = new MemoryStream();
                stream.CopyTo(buffer);
                buffer.Position = 0;
                iconStream = buffer;
                return new Icon(buffer);
            }
        }
        catch
        {
        }

        return SystemIcons.Application;
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        LanguageService.Instance.LanguageChanged -= OnLanguageChanged;
        _notifyIcon.DoubleClick -= OnNotifyIconDoubleClick;
        _notifyIcon.Visible = false;
        _notifyIcon.Dispose();
        _showItem.Dispose();
        _exitItem.Dispose();
        _iconStream?.Dispose();
    }
}
