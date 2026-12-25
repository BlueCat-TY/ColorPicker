using System.Windows.Input;
using System.Windows.Media;
using ColorPicker.App.Models;
using ColorPicker.App.Views;

namespace ColorPicker.App.Services;

internal static class ScreenCaptureSession
{
    internal static int FindMonitorIndex(IReadOnlyList<CapturedMonitor> monitors, int screenX, int screenY)
    {
        for (var index = 0; index < monitors.Count; index++)
        {
            if (monitors[index].Contains(screenX, screenY))
            {
                return index;
            }
        }

        return 0;
    }

    public static async Task<Color?> CaptureAsync(IReadOnlyList<CapturedMonitor> monitors)
    {
        if (monitors.Count == 0)
        {
            throw new InvalidOperationException("未检测到可用显示器。");
        }

        var windows = monitors.Select(monitor => new CaptureOverlayWindow(monitor)).ToList();
        var completion = new TaskCompletionSource<Color?>(TaskCreationOptions.RunContinuationsAsynchronously);
        var finishing = false;

        foreach (var window in windows)
        {
            var overlay = window;
            overlay.ColorSelected += color => completion.TrySetResult(color);
            overlay.CaptureCancelled += () => completion.TrySetResult(null);
            overlay.Closed += (_, _) =>
            {
                if (!finishing)
                {
                    completion.TrySetResult(null);
                }
            };
        }

        try
        {
            foreach (var window in windows)
            {
                window.Show();
            }

            foreach (var window in windows)
            {
                window.PlaceOnMonitor();
                window.Opacity = 1;
            }

            if (ScreenCaptureService.TryGetCursorPosition(out var cursorX, out var cursorY))
            {
                var active = windows[FindMonitorIndex(monitors, cursorX, cursorY)];
                active.PlaceOnMonitor();
                active.UpdateLayout();
                active.RefreshPointer();
                active.Activate();
                Keyboard.Focus(active);
            }
            else
            {
                windows[0].PlaceOnMonitor();
                windows[0].UpdateLayout();
                windows[0].RefreshPointer();
                windows[0].Activate();
                Keyboard.Focus(windows[0]);
            }

            return await completion.Task;
        }
        finally
        {
            finishing = true;
            foreach (var window in windows)
            {
                try
                {
                    if (window.IsLoaded)
                    {
                        window.Close();
                    }
                }
                catch
                {
                }
            }
        }
    }
}