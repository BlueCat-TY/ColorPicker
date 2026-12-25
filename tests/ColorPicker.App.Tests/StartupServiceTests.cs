using ColorPicker.App.Services;
using Microsoft.Win32;

namespace ColorPicker.App.Tests;

public class StartupServiceTests
{
    [Fact]
    public void SetEnabled_WritesQuotedPathAndRemovesValue()
    {
        const string runKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
        var valueName = $"ColorPicker.Tests.{Guid.NewGuid():N}";
        const string executablePath = @"C:\Program Files\ColorPicker\ColorPicker.exe";

        try
        {
            StartupService.SetEnabled(true, valueName, executablePath);

            Assert.True(StartupService.IsEnabled(valueName));
            using (var key = Registry.CurrentUser.OpenSubKey(runKeyPath, writable: false))
            {
                Assert.NotNull(key);
                Assert.Equal($"\"{executablePath}\"", key.GetValue(valueName));
                Assert.Equal(RegistryValueKind.String, key.GetValueKind(valueName));
            }

            StartupService.SetEnabled(false, valueName, executablePath);

            Assert.False(StartupService.IsEnabled(valueName));
            using (var key = Registry.CurrentUser.OpenSubKey(runKeyPath, writable: false))
            {
                Assert.Null(key?.GetValue(valueName));
            }
        }
        finally
        {
            StartupService.SetEnabled(false, valueName, executablePath);
        }
    }
}
