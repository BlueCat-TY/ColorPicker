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
                Assert.Equal($"\"{executablePath}\" {StartupService.StartupArgument}", key.GetValue(valueName));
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

    [Theory]
    [InlineData(new[] { "--startup" }, true)]
    [InlineData(new[] { "--STARTUP" }, true)]
    [InlineData(new[] { "--other", "--startup" }, true)]
    [InlineData(new[] { "--other" }, false)]
    [InlineData(new string[0], false)]
    public void IsStartupLaunch_DetectsStartupArgument(string[] args, bool expected)
    {
        Assert.Equal(expected, StartupService.IsStartupLaunch(args));
    }

    [Theory]
    [InlineData(new[] { "--startup" }, true, true)]
    [InlineData(new[] { "--startup" }, false, false)]
    [InlineData(new string[0], true, false)]
    [InlineData(new[] { "--other" }, true, false)]
    [InlineData(new[] { "--other", "--startup" }, true, true)]
    public void ShouldStartHidden_RequiresStartupLaunchAndSilentStartup(
        string[] args,
        bool silentStartup,
        bool expected)
    {
        Assert.Equal(expected, StartupService.ShouldStartHidden(args, silentStartup));
    }
}
