using Microsoft.Win32;

namespace ColorPicker.App.Services;

public static class StartupService
{
    private const string RunKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
    internal const string DefaultValueName = "ColorPicker";
    public const string StartupArgument = "--startup";

    public static bool IsEnabled() => IsEnabled(DefaultValueName);

    public static bool IsStartupLaunch(IEnumerable<string> args) =>
        args.Any(arg => string.Equals(arg, StartupArgument, StringComparison.OrdinalIgnoreCase));

    public static bool ShouldStartHidden(IEnumerable<string> args, bool minimizeToTray) =>
        minimizeToTray && IsStartupLaunch(args);

    public static void SetEnabled(bool enabled)
    {
        if (!enabled)
        {
            SetEnabled(false, DefaultValueName, string.Empty);
            return;
        }

        var executablePath = Environment.ProcessPath;
        if (string.IsNullOrWhiteSpace(executablePath))
        {
            throw new InvalidOperationException("无法确定应用程序路径。");
        }

        SetEnabled(true, DefaultValueName, executablePath);
    }

    public static void UpgradeLegacyRegistration()
    {
        try
        {
            var executablePath = Environment.ProcessPath;
            if (string.IsNullOrWhiteSpace(executablePath))
            {
                return;
            }

            using var key = Registry.CurrentUser.OpenSubKey(RunKeyPath, writable: true);
            if (key?.GetValue(DefaultValueName) is not string value)
            {
                return;
            }

            if (string.Equals(value, $"\"{executablePath}\"", StringComparison.OrdinalIgnoreCase))
            {
                key.SetValue(DefaultValueName, BuildCommand(executablePath), RegistryValueKind.String);
            }
        }
        catch
        {
        }
    }

    internal static bool IsEnabled(string valueName)
    {
        using var key = Registry.CurrentUser.OpenSubKey(RunKeyPath, writable: false);
        return key?.GetValue(valueName) is string value && !string.IsNullOrWhiteSpace(value);
    }

    internal static void SetEnabled(bool enabled, string valueName, string executablePath)
    {
        using var key = Registry.CurrentUser.CreateSubKey(RunKeyPath, writable: true)
            ?? throw new InvalidOperationException("无法打开 Windows 启动项注册表。");

        if (!enabled)
        {
            key.DeleteValue(valueName, throwOnMissingValue: false);
            return;
        }

        if (string.IsNullOrWhiteSpace(executablePath))
        {
            throw new ArgumentException("应用程序路径不能为空。", nameof(executablePath));
        }

        key.SetValue(valueName, BuildCommand(executablePath), RegistryValueKind.String);
    }

    private static string BuildCommand(string executablePath) =>
        $"\"{executablePath}\" {StartupArgument}";
}
