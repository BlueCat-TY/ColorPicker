using System.Windows;
using ColorPicker.App.Models;
using Microsoft.Win32;

namespace ColorPicker.App.Services;

public static class ThemeService
{
    private const string LightSource = "pack://application:,,,/ColorPicker;component/Themes/Light.xaml";
    private const string DarkSource = "pack://application:,,,/ColorPicker;component/Themes/Dark.xaml";

    public static AppTheme CurrentMode { get; private set; } = AppTheme.System;
    public static AppTheme EffectiveTheme { get; private set; } = AppTheme.Light;
    public static event EventHandler? ThemeChanged;

    public static void ApplyTheme(AppTheme mode, bool persist = true)
    {
        var effective = mode == AppTheme.System ? ResolveSystemTheme() : mode;
        ApplyResourceDictionary(effective);

        CurrentMode = mode;
        EffectiveTheme = effective;
        if (persist)
        {
            try
            {
                SettingsStore.UpdateTheme(mode);
            }
            catch
            {
            }
        }

        ThemeChanged?.Invoke(null, EventArgs.Empty);
    }

    public static void ToggleLightDark()
    {
        ApplyTheme(EffectiveTheme == AppTheme.Dark ? AppTheme.Light : AppTheme.Dark);
    }

    private static void ApplyResourceDictionary(AppTheme effective)
    {
        var resources = Application.Current?.Resources;
        if (resources is null)
        {
            return;
        }

        var dictionaries = resources.MergedDictionaries;
        var existingIndex = -1;
        for (var index = 0; index < dictionaries.Count; index++)
        {
            var source = dictionaries[index].Source?.OriginalString;
            if (!IsThemeSource(source))
            {
                continue;
            }

            if (existingIndex < 0)
            {
                existingIndex = index;
            }
            else
            {
                dictionaries.RemoveAt(index);
                index--;
            }
        }

        var replacement = new ResourceDictionary
        {
            Source = new Uri(effective == AppTheme.Dark ? DarkSource : LightSource, UriKind.Absolute)
        };
        ColorBackgroundService.Refresh(replacement);

        if (existingIndex >= 0)
        {
            dictionaries[existingIndex] = replacement;
        }
        else
        {
            dictionaries.Insert(0, replacement);
        }
    }

    private static bool IsThemeSource(string? source)
    {
        return source is not null &&
               (source.EndsWith("Themes/Light.xaml", StringComparison.OrdinalIgnoreCase) ||
                source.EndsWith("Themes/Dark.xaml", StringComparison.OrdinalIgnoreCase));
    }

    private static AppTheme ResolveSystemTheme()
    {
        try
        {
            var value = Registry.GetValue(
                @"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize",
                "AppsUseLightTheme",
                1);

            return value is int enabled && enabled == 0 ? AppTheme.Dark : AppTheme.Light;
        }
        catch
        {
            return AppTheme.Light;
        }
    }
}