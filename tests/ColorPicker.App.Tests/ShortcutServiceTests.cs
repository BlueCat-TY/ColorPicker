using System.Windows.Input;
using ColorPicker.App.Services;
using Microsoft.Win32;

namespace ColorPicker.App.Tests;

public class ShortcutServiceTests
{
    [Fact]
    public void SaveAndLoad_RoundTripsModifiersAndKey()
    {
        var valueName = $"ColorPicker.Tests.{Guid.NewGuid():N}";
        var gesture = new ShortcutGesture(Key.K, ModifierKeys.Control | ModifierKeys.Shift);

        try
        {
            ShortcutService.Save(gesture, valueName);

            Assert.Equal(gesture, ShortcutService.Load(valueName));
            Assert.Equal("Ctrl + Shift + K", gesture.DisplayText);
            Assert.Equal("Control+Shift+K", gesture.StorageText);
            Assert.Equal("Ctrl + Shift + X", ShortcutGesture.Default.DisplayText);
        }
        finally
        {
            DeleteTestValue(valueName);
        }
    }

    [Fact]
    public void Load_InvalidStoredValue_FallsBackToDefault()
    {
        var valueName = $"ColorPicker.Tests.{Guid.NewGuid():N}";

        try
        {
            using (var key = Registry.CurrentUser.CreateSubKey(ShortcutService.SettingsKeyPath, writable: true))
            {
                key.SetValue(valueName, "NotAValidShortcut", RegistryValueKind.String);
            }

            Assert.Equal(ShortcutGesture.Default, ShortcutService.Load(valueName));
        }
        finally
        {
            DeleteTestValue(valueName);
        }
    }

    [Fact]
    public void DefaultShortcut_UsesModifierComboAndIsGlobalSafe()
    {
        Assert.Equal(new ShortcutGesture(Key.X, ModifierKeys.Control | ModifierKeys.Shift), ShortcutGesture.Default);
        Assert.True(ShortcutGesture.Default.IsGlobalSafe);
        Assert.False(new ShortcutGesture(Key.E, ModifierKeys.None).IsGlobalSafe);
        Assert.False(new ShortcutGesture(Key.D5, ModifierKeys.None).IsGlobalSafe);
        Assert.True(new ShortcutGesture(Key.F2, ModifierKeys.None).IsGlobalSafe);
        Assert.True(new ShortcutGesture(Key.E, ModifierKeys.Alt).IsGlobalSafe);
    }

    [Fact]
    public void Win32Modifiers_MapAllModifierKeys()
    {
        Assert.Equal(0u, GlobalHotkeyService.ToWin32Modifiers(ModifierKeys.None));
        Assert.Equal(0x0001u, GlobalHotkeyService.ToWin32Modifiers(ModifierKeys.Alt));
        Assert.Equal(0x0002u, GlobalHotkeyService.ToWin32Modifiers(ModifierKeys.Control));
        Assert.Equal(0x0004u, GlobalHotkeyService.ToWin32Modifiers(ModifierKeys.Shift));
        Assert.Equal(0x0008u, GlobalHotkeyService.ToWin32Modifiers(ModifierKeys.Windows));
        Assert.Equal(
            0x000Fu,
            GlobalHotkeyService.ToWin32Modifiers(
                ModifierKeys.Control | ModifierKeys.Alt | ModifierKeys.Shift | ModifierKeys.Windows));
    }

    private static void DeleteTestValue(string valueName)
    {
        using var key = Registry.CurrentUser.OpenSubKey(ShortcutService.SettingsKeyPath, writable: true);
        key?.DeleteValue(valueName, throwOnMissingValue: false);
    }
}