using System.Runtime.InteropServices;
using System.Windows.Input;
using System.Windows.Interop;

namespace ColorPicker.App.Services;

public sealed class GlobalHotkeyService : IDisposable
{
    private const int WmHotkey = 0x0312;
    private const int HotkeyId = 0x434B;
    private const uint ModAlt = 0x0001;
    private const uint ModControl = 0x0002;
    private const uint ModShift = 0x0004;
    private const uint ModWin = 0x0008;
    private const uint ModNoRepeat = 0x4000;

    private IntPtr _windowHandle;
    private HwndSource? _source;
    private bool _registered;

    public event EventHandler? Pressed;

    public bool IsRegistered => _registered;

    public bool Register(IntPtr windowHandle, ShortcutGesture gesture)
    {
        Unregister();
        if (windowHandle == IntPtr.Zero)
        {
            return false;
        }

        var virtualKey = KeyInterop.VirtualKeyFromKey(gesture.Key);
        if (virtualKey == 0)
        {
            return false;
        }

        var source = HwndSource.FromHwnd(windowHandle);
        if (source is null)
        {
            return false;
        }

        var flags = ToWin32Modifiers(gesture.Modifiers) | ModNoRepeat;
        if (!RegisterHotKey(windowHandle, HotkeyId, flags, (uint)virtualKey))
        {
            return false;
        }

        _windowHandle = windowHandle;
        _source = source;
        _source.AddHook(WndProc);
        _registered = true;
        return true;
    }

    public void Unregister()
    {
        if (_source is not null)
        {
            _source.RemoveHook(WndProc);
            _source = null;
        }

        if (_registered && _windowHandle != IntPtr.Zero)
        {
            UnregisterHotKey(_windowHandle, HotkeyId);
        }

        _registered = false;
        _windowHandle = IntPtr.Zero;
    }

    public void Dispose() => Unregister();

    internal static uint ToWin32Modifiers(ModifierKeys modifiers)
    {
        var flags = 0u;
        if ((modifiers & ModifierKeys.Alt) != 0)
        {
            flags |= ModAlt;
        }

        if ((modifiers & ModifierKeys.Control) != 0)
        {
            flags |= ModControl;
        }

        if ((modifiers & ModifierKeys.Shift) != 0)
        {
            flags |= ModShift;
        }

        if ((modifiers & ModifierKeys.Windows) != 0)
        {
            flags |= ModWin;
        }

        return flags;
    }

    private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (msg == WmHotkey && wParam.ToInt32() == HotkeyId)
        {
            handled = true;
            Pressed?.Invoke(this, EventArgs.Empty);
        }

        return IntPtr.Zero;
    }

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool UnregisterHotKey(IntPtr hWnd, int id);
}