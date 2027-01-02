using System.Windows;
using System.Windows.Media;
using ColorPicker.App.Models;
using Microsoft.Win32;

namespace ColorPicker.App.Services;

public static class ThemeService
{
    private const string LightSource = "pack://application:,,,/ColorPicker;component/Themes/Light.xaml";
    private const string DarkSource = "pack://application:,,,/ColorPicker;component/Themes/Dark.xaml";

    public static AppTheme CurrentMode { get; private set; } = AppTheme.System;
    public static AppTheme EffectiveTheme { get; private set; } = AppTheme.Light;
    public static AccentColor CurrentAccent { get; private set; } = AccentColorCatalog.Default;
    public static event EventHandler? ThemeChanged;

    public static void PrimeAccent(string? accentId) =>
        CurrentAccent = AccentColorCatalog.Resolve(accentId);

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

    public static void ApplyAccentColor(AccentColor accent, bool persist = true)
    {
        CurrentAccent = accent ?? AccentColorCatalog.Default;
        ApplyResourceDictionary(EffectiveTheme);
        if (persist)
        {
            try
            {
                SettingsStore.UpdateAccentColor(CurrentAccent.Id);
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

    internal static void ApplyAccentOverrides(ResourceDictionary resources, bool isDark)
    {
        var activeAccent = AccentColorCatalog.ResolveForTheme(CurrentAccent, isDark);
        var color = AccentColorCatalog.GetColor(activeAccent, isDark);
        var foreground = AccentColorCatalog.ResolveForeground(color);
        var background = isDark ? Color.FromRgb(0x1E, 0x1E, 0x1F) : Color.FromRgb(0xFA, 0xFA, 0xFA);
        var textColor = AccentColorCatalog.ResolveTextColor(color, background);

        resources["SettingsAccentBrush"] = CreateFrozenBrush(color);
        resources["SettingsAccentTextBrush"] = CreateFrozenBrush(textColor);
        resources["SettingsAccentForegroundBrush"] = CreateFrozenBrush(foreground);
        resources["SettingsAccentTintBrush"] = CreateFrozenBrush(
            Color.FromArgb(isDark ? (byte)0x26 : (byte)0x1F, color.R, color.G, color.B));
        var softColor = AccentColorCatalog.Shade(color, isDark ? -0.20 : -0.32);
        resources["SettingsAccentSoftBrush"] = CreateFrozenBrush(softColor);
        resources["SettingsAccentSoftForegroundBrush"] = CreateFrozenBrush(
            isDark ? Color.FromRgb(0x1A, 0x1A, 0x1A) : AccentColorCatalog.ResolveForeground(softColor));
        resources["SettingsAccentHoverBrush"] = CreateFrozenBrush(
            isDark ? AccentColorCatalog.Shade(color, -0.12) : AccentColorCatalog.Shade(color, 0.12));
        resources["SettingsAccentButtonHoverBrush"] = CreateFrozenBrush(
            AccentColorCatalog.Shade(color, 0.14));
        resources["SettingsDropdownBadgeBrush"] = CreateFrozenBrush(color);
        resources["SettingsNavSelectedBrush"] = CreateFrozenBrush(color);
        resources["SettingsNavSelectedTextBrush"] = CreateFrozenBrush(foreground);
        resources["CopyButtonAccentBrush"] = CreateFrozenBrush(color);

        var gradient = new LinearGradientBrush
        {
            StartPoint = new Point(0, 0),
            EndPoint = new Point(0, 1)
        };
        gradient.GradientStops.Add(new GradientStop(AccentColorCatalog.Shade(color, -0.12), 0));
        gradient.GradientStops.Add(new GradientStop(AccentColorCatalog.Shade(color, 0.06), 1));
        gradient.Freeze();
        resources["SettingsSwitchOnBrush"] = gradient;
    }

    private static SolidColorBrush CreateFrozenBrush(Color color)
    {
        var brush = new SolidColorBrush(color);
        brush.Freeze();
        return brush;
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
