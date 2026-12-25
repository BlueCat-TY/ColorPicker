using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using ColorPicker.App.Models;

namespace ColorPicker.App.Services;

internal static class ScreenCaptureService
{
    private const uint SrcCopy = 0x00CC0020;
    private const uint CaptureBlt = 0x40000000;
    private const uint DibRgbColors = 0;
    private const int EffectiveDpi = 0;

    public static IReadOnlyList<CapturedMonitor> CaptureAllMonitors()
    {
        var monitors = EnumerateMonitors();
        if (monitors.Count == 0)
        {
            throw new InvalidOperationException("未检测到可用显示器。");
        }

        var screenDc = GetDC(IntPtr.Zero);
        if (screenDc == IntPtr.Zero)
        {
            throw new Win32Exception(Marshal.GetLastWin32Error(), "无法获取屏幕设备上下文。");
        }

        try
        {
            var captures = new List<CapturedMonitor>(monitors.Count);
            foreach (var monitor in monitors)
            {
                captures.Add(CaptureMonitor(screenDc, monitor));
            }

            return captures;
        }
        finally
        {
            ReleaseDC(IntPtr.Zero, screenDc);
        }
    }

    public static bool TryGetCursorPosition(out int screenX, out int screenY)
    {
        if (GetCursorPos(out var point))
        {
            screenX = point.X;
            screenY = point.Y;
            return true;
        }

        screenX = 0;
        screenY = 0;
        return false;
    }

    internal static IReadOnlyList<MonitorDescriptor> EnumerateMonitors()
    {
        var monitors = new List<MonitorDescriptor>();
        MonitorEnumProc callback = (monitorHandle, _, ref _, _) =>
        {
            var info = new MonitorInfo
            {
                Size = Marshal.SizeOf<MonitorInfo>()
            };
            if (!GetMonitorInfo(monitorHandle, ref info))
            {
                return true;
            }

            var bounds = new Int32Rect(
                info.Monitor.Left,
                info.Monitor.Top,
                info.Monitor.Right - info.Monitor.Left,
                info.Monitor.Bottom - info.Monitor.Top);
            if (bounds.Width <= 0 || bounds.Height <= 0)
            {
                return true;
            }

            monitors.Add(new MonitorDescriptor(
                monitorHandle,
                bounds,
                (info.Flags & 1) != 0,
                GetDpiScale(monitorHandle)));
            return true;
        };

        if (!EnumDisplayMonitors(IntPtr.Zero, IntPtr.Zero, callback, IntPtr.Zero))
        {
            throw new Win32Exception(Marshal.GetLastWin32Error(), "无法枚举显示器。");
        }

        return monitors
            .OrderBy(monitor => monitor.Bounds.X)
            .ThenBy(monitor => monitor.Bounds.Y)
            .ToArray();
    }

    private static CapturedMonitor CaptureMonitor(IntPtr screenDc, MonitorDescriptor monitor)
    {
        var width = monitor.Bounds.Width;
        var height = monitor.Bounds.Height;
        var memoryDc = CreateCompatibleDC(screenDc);
        if (memoryDc == IntPtr.Zero)
        {
            throw new Win32Exception(Marshal.GetLastWin32Error(), "无法创建屏幕捕获设备上下文。");
        }

        var bitmap = IntPtr.Zero;
        var previousObject = IntPtr.Zero;
        var bitmapSelected = false;
        try
        {
            bitmap = CreateCompatibleBitmap(screenDc, width, height);
            if (bitmap == IntPtr.Zero)
            {
                throw new Win32Exception(Marshal.GetLastWin32Error(), "无法创建屏幕捕获位图。");
            }

            previousObject = SelectObject(memoryDc, bitmap);
            bitmapSelected = true;
            if (!BitBlt(
                    memoryDc,
                    0,
                    0,
                    width,
                    height,
                    screenDc,
                    monitor.Bounds.X,
                    monitor.Bounds.Y,
                    SrcCopy | CaptureBlt))
            {
                throw new Win32Exception(Marshal.GetLastWin32Error(), "屏幕画面捕获失败，可能包含受保护内容。");
            }

            SelectObject(memoryDc, previousObject);
            bitmapSelected = false;

            var stride = width * 4;
            var pixels = new byte[stride * height];
            var header = new BitmapInfoHeader
            {
                Size = (uint)Marshal.SizeOf<BitmapInfoHeader>(),
                Width = width,
                Height = -height,
                Planes = 1,
                BitCount = 32,
                Compression = 0
            };
            var lines = GetDIBits(
                memoryDc,
                bitmap,
                0,
                (uint)height,
                pixels,
                ref header,
                DibRgbColors);
            if (lines != height)
            {
                throw new Win32Exception(Marshal.GetLastWin32Error(), "无法读取捕获的屏幕像素。");
            }

            var image = BitmapSource.Create(
                width,
                height,
                96,
                96,
                PixelFormats.Bgr32,
                palette: null,
                pixels,
                stride);
            image.Freeze();
            return new CapturedMonitor(monitor.Bounds, monitor.DpiScale, image, pixels, stride);
        }
        finally
        {
            if (bitmapSelected)
            {
                SelectObject(memoryDc, previousObject);
            }

            if (bitmap != IntPtr.Zero)
            {
                DeleteObject(bitmap);
            }

            DeleteDC(memoryDc);
        }
    }

    private static double GetDpiScale(IntPtr monitorHandle)
    {
        try
        {
            if (GetDpiForMonitor(monitorHandle, EffectiveDpi, out var dpiX, out _) == 0 && dpiX > 0)
            {
                return dpiX / 96d;
            }
        }
        catch (DllNotFoundException)
        {
        }
        catch (EntryPointNotFoundException)
        {
        }

        return 1d;
    }

    internal readonly record struct MonitorDescriptor(
        IntPtr Handle,
        Int32Rect Bounds,
        bool IsPrimary,
        double DpiScale);

    [StructLayout(LayoutKind.Sequential)]
    private struct NativePoint
    {
        public int X;
        public int Y;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct NativeRect
    {
        public int Left;
        public int Top;
        public int Right;
        public int Bottom;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct MonitorInfo
    {
        public int Size;
        public NativeRect Monitor;
        public NativeRect Work;
        public uint Flags;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct BitmapInfoHeader
    {
        public uint Size;
        public int Width;
        public int Height;
        public ushort Planes;
        public ushort BitCount;
        public uint Compression;
        public uint SizeImage;
        public int XPelsPerMeter;
        public int YPelsPerMeter;
        public uint ClrUsed;
        public uint ClrImportant;
    }

    [UnmanagedFunctionPointer(CallingConvention.Winapi)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private delegate bool MonitorEnumProc(
        IntPtr monitorHandle,
        IntPtr deviceContext,
        ref NativeRect monitorRect,
        IntPtr data);

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool EnumDisplayMonitors(
        IntPtr deviceContext,
        IntPtr clipRect,
        MonitorEnumProc callback,
        IntPtr data);

    [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetMonitorInfo(IntPtr monitorHandle, ref MonitorInfo info);

    [DllImport("shcore.dll")]
    private static extern int GetDpiForMonitor(
        IntPtr monitorHandle,
        int dpiType,
        out uint dpiX,
        out uint dpiY);

    [DllImport("user32.dll")]
    private static extern IntPtr GetDC(IntPtr windowHandle);

    [DllImport("user32.dll")]
    private static extern int ReleaseDC(IntPtr windowHandle, IntPtr deviceContext);

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetCursorPos(out NativePoint point);

    [DllImport("gdi32.dll", SetLastError = true)]
    private static extern IntPtr CreateCompatibleDC(IntPtr deviceContext);

    [DllImport("gdi32.dll", SetLastError = true)]
    private static extern IntPtr CreateCompatibleBitmap(IntPtr deviceContext, int width, int height);

    [DllImport("gdi32.dll")]
    private static extern IntPtr SelectObject(IntPtr deviceContext, IntPtr graphicsObject);

    [DllImport("gdi32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool BitBlt(
        IntPtr destinationDc,
        int destinationX,
        int destinationY,
        int width,
        int height,
        IntPtr sourceDc,
        int sourceX,
        int sourceY,
        uint rasterOperation);

    [DllImport("gdi32.dll", SetLastError = true)]
    private static extern int GetDIBits(
        IntPtr deviceContext,
        IntPtr bitmap,
        uint startScan,
        uint scanLines,
        [Out] byte[] bits,
        ref BitmapInfoHeader bitmapInfo,
        uint usage);

    [DllImport("gdi32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool DeleteObject(IntPtr graphicsObject);

    [DllImport("gdi32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool DeleteDC(IntPtr deviceContext);
}