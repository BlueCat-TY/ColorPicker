using System.Globalization;
using System.IO;
using System.Text.Json;
using System.Windows.Media;
using ColorPicker.App.Models;

namespace ColorPicker.App.Services;

public static class SettingsStore
{
    private const int CurrentSchemaVersion = 1;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = true
    };

    private static AppSettings _current = AppSettings.Default;
    private static string? _settingsPath;
    private static bool _initialized;

    public static AppSettings Current => _current;

    public static event EventHandler? HomeColorFormatsChanged;

    public static event EventHandler? CustomColorFormatsChanged;

    public static string DefaultSettingsPath
    {
        get
        {
            return Path.Combine(ExecutableDirectory, "Config", "settings.json");
        }
    }

    private static string ExecutableDirectory
    {
        get
        {
            var executablePath = Environment.ProcessPath;
            var directory = !string.IsNullOrWhiteSpace(executablePath)
                ? Path.GetDirectoryName(executablePath)
                : null;
            return directory ?? AppContext.BaseDirectory;
        }
    }

    public static void Initialize()
    {
        var settingsPath = DefaultSettingsPath;
        TryMigrateLegacySettings(settingsPath);
        Initialize(settingsPath);
    }

    private static void TryMigrateLegacySettings(string settingsPath)
    {
        try
        {
            if (File.Exists(settingsPath))
            {
                return;
            }

            var legacyPath = Path.Combine(ExecutableDirectory, "settings.json");
            if (!File.Exists(legacyPath))
            {
                return;
            }

            var directory = Path.GetDirectoryName(settingsPath);
            if (directory is null)
            {
                return;
            }

            Directory.CreateDirectory(directory);
            File.Move(legacyPath, settingsPath);
        }
        catch (IOException)
        {
        }
        catch (UnauthorizedAccessException)
        {
        }
    }

    internal static void Initialize(string path)
    {
        _settingsPath = Path.GetFullPath(path);
        _current = Load(_settingsPath);
        _initialized = true;
        if (!File.Exists(_settingsPath))
        {
            PersistCurrent();
        }
    }

    public static void UpdateTheme(AppTheme theme)
    {
        _current = _current with { Theme = theme };
        PersistCurrent();
    }

    public static void UpdateHistory(IReadOnlyList<Color> history)
    {
        _current = _current with { History = NormalizeColors(history) };
        PersistCurrent();
    }

    public static void UpdateMinimizeToTray(bool minimizeToTray)
    {
        _current = _current with { MinimizeToTray = minimizeToTray };
        PersistCurrent();
    }

    public static void UpdateSilentStartup(bool silentStartup)
    {
        _current = _current with { SilentStartup = silentStartup };
        PersistCurrent();
    }

    public static void UpdateAccentColor(string accentColor)
    {
        _current = _current with { AccentColor = AccentColorCatalog.Resolve(accentColor).Id };
        PersistCurrent();
    }

    public static void UpdateLanguage(string language)
    {
        _current = _current with { Language = NormalizeLanguageCode(language) };
        PersistCurrent();
    }

    public static void UpdateHomeColorFormats(IReadOnlyList<string> formats)
    {
        var normalized = ColorFormatCatalog.NormalizeSelection(formats, _current.CustomColorFormats);
        if (normalized.Count != ColorFormatCatalog.RequiredCount)
        {
            throw new ArgumentException("必须选择 3 个颜色格式。", nameof(formats));
        }

        _current = _current with { HomeColorFormats = normalized };
        PersistCurrent();
        HomeColorFormatsChanged?.Invoke(null, EventArgs.Empty);
    }

    public static void AddCustomColorFormat(string format)
    {
        if (!ColorFormatCatalog.TryResolveKnownFormat(format, out var canonical) ||
            ColorFormatCatalog.IsBuiltIn(canonical) ||
            _current.CustomColorFormats.Any(
                existing => string.Equals(existing, canonical, StringComparison.OrdinalIgnoreCase)))
        {
            throw new ArgumentException("无效或重复的颜色格式标签。", nameof(format));
        }

        _current = _current with
        {
            CustomColorFormats = [.. _current.CustomColorFormats, canonical]
        };
        PersistCurrent();
        CustomColorFormatsChanged?.Invoke(null, EventArgs.Empty);
    }

    public static void RemoveCustomColorFormat(string format)
    {
        var remaining = _current.CustomColorFormats
            .Where(existing => !string.Equals(existing, format, StringComparison.OrdinalIgnoreCase))
            .ToArray();
        if (remaining.Length == _current.CustomColorFormats.Count)
        {
            return;
        }

        var homeFormats = ColorFormatCatalog.NormalizeStored(_current.HomeColorFormats, remaining);
        var homeChanged = !homeFormats.SequenceEqual(
            _current.HomeColorFormats,
            StringComparer.OrdinalIgnoreCase);
        _current = _current with
        {
            CustomColorFormats = remaining,
            HomeColorFormats = homeFormats
        };
        PersistCurrent();
        CustomColorFormatsChanged?.Invoke(null, EventArgs.Empty);
        if (homeChanged)
        {
            HomeColorFormatsChanged?.Invoke(null, EventArgs.Empty);
        }
    }

    internal static AppSettings Load(string path)
    {
        if (!File.Exists(path))
        {
            return AppSettings.Default;
        }

        try
        {
            var json = File.ReadAllText(path);
            var dto = JsonSerializer.Deserialize<SettingsDto>(json, JsonOptions);
            if (dto is null ||
                dto.SchemaVersion != CurrentSchemaVersion ||
                !TryParseTheme(dto.Theme, out var theme) ||
                dto.History is null)
            {
                BackupCorruptFile(path);
                return AppSettings.Default;
            }

            var language = NormalizeLanguageCode(dto.Language);
            var customFormats = ColorFormatCatalog.NormalizeCustomFormats(dto.CustomColorFormats);
            return new AppSettings(theme, NormalizeHistory(dto.History), dto.MinimizeToTray, language, dto.SilentStartup)
            {
                HomeColorFormats = ColorFormatCatalog.NormalizeStored(dto.HomeColorFormats, customFormats),
                AccentColor = AccentColorCatalog.Resolve(dto.AccentColor).Id,
                CustomColorFormats = customFormats
            };
        }
        catch (JsonException)
        {
            BackupCorruptFile(path);
            return AppSettings.Default;
        }
        catch (IOException)
        {
            return AppSettings.Default;
        }
        catch (UnauthorizedAccessException)
        {
            return AppSettings.Default;
        }
    }

    internal static void Save(AppSettings settings, string path)
    {
        var fullPath = Path.GetFullPath(path);
        var directory = Path.GetDirectoryName(fullPath)
            ?? throw new InvalidOperationException("无法确定设置文件目录。");
        Directory.CreateDirectory(directory);

        var history = NormalizeColors(settings.History)
            .Select(ToHex)
            .ToArray();
        var customFormats = ColorFormatCatalog.NormalizeCustomFormats(settings.CustomColorFormats);
        var dto = new SettingsDto
        {
            SchemaVersion = CurrentSchemaVersion,
            Theme = FormatTheme(settings.Theme),
            History = history,
            MinimizeToTray = settings.MinimizeToTray,
            Language = NormalizeLanguageCode(settings.Language),
            SilentStartup = settings.SilentStartup,
            AccentColor = AccentColorCatalog.Resolve(settings.AccentColor).Id,
            HomeColorFormats = ColorFormatCatalog.NormalizeStored(settings.HomeColorFormats, customFormats).ToArray(),
            CustomColorFormats = customFormats.ToArray()
        };

        var temporaryPath = Path.Combine(
            directory,
            $".{Path.GetFileName(fullPath)}.{Guid.NewGuid():N}.tmp");
        try
        {
            using (var stream = new FileStream(
                       temporaryPath,
                       FileMode.CreateNew,
                       FileAccess.Write,
                       FileShare.None,
                       bufferSize: 4096,
                       FileOptions.WriteThrough))
            {
                JsonSerializer.Serialize(stream, dto, JsonOptions);
                stream.Flush(flushToDisk: true);
            }

            if (File.Exists(fullPath))
            {
                File.Replace(temporaryPath, fullPath, destinationBackupFileName: null, ignoreMetadataErrors: true);
            }
            else
            {
                File.Move(temporaryPath, fullPath);
            }
        }
        finally
        {
            try
            {
                if (File.Exists(temporaryPath))
                {
                    File.Delete(temporaryPath);
                }
            }
            catch
            {
            }
        }
    }

    private static void PersistCurrent()
    {
        if (!_initialized || _settingsPath is null)
        {
            return;
        }

        Save(_current, _settingsPath);
    }

    private static IReadOnlyList<Color> NormalizeHistory(IEnumerable<string?> values)
    {
        var colors = new List<Color>();
        foreach (var value in values)
        {
            if (!TryParseHex(value, out var color) || colors.Any(existing => SameColor(existing, color)))
            {
                continue;
            }

            colors.Add(color);
            if (colors.Count == ColorState.MaxHistoryCount)
            {
                break;
            }
        }

        return colors.ToArray();
    }

    private static IReadOnlyList<Color> NormalizeColors(IEnumerable<Color> colors)
    {
        var normalized = new List<Color>();
        foreach (var color in colors)
        {
            if (normalized.Any(existing => SameColor(existing, color)))
            {
                continue;
            }

            normalized.Add(Color.FromRgb(color.R, color.G, color.B));
            if (normalized.Count == ColorState.MaxHistoryCount)
            {
                break;
            }
        }

        return normalized.ToArray();
    }

    private static bool TryParseHex(string? value, out Color color)
    {
        color = default;
        if (string.IsNullOrWhiteSpace(value))
        {
            return false;
        }

        var span = value.Trim().AsSpan();
        if (span[0] == '#')
        {
            span = span[1..];
        }

        if (span.Length != 6 ||
            !int.TryParse(span, NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out var rgb))
        {
            return false;
        }

        color = Color.FromRgb(
            (byte)(rgb >> 16),
            (byte)(rgb >> 8),
            (byte)rgb);
        return true;
    }

    private static bool TryParseTheme(string? value, out AppTheme theme)
    {
        if (string.Equals(value, "system", StringComparison.OrdinalIgnoreCase))
        {
            theme = AppTheme.System;
            return true;
        }

        if (string.Equals(value, "light", StringComparison.OrdinalIgnoreCase))
        {
            theme = AppTheme.Light;
            return true;
        }

        if (string.Equals(value, "dark", StringComparison.OrdinalIgnoreCase))
        {
            theme = AppTheme.Dark;
            return true;
        }

        theme = AppTheme.System;
        return false;
    }

    private static string FormatTheme(AppTheme theme) => theme switch
    {
        AppTheme.System => "system",
        AppTheme.Light => "light",
        AppTheme.Dark => "dark",
        _ => throw new ArgumentOutOfRangeException(nameof(theme), theme, "不支持的主题。")
    };

    internal static string NormalizeLanguageCode(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return "zh-CN";
        }

        var trimmed = value.Trim();
        if (string.Equals(trimmed, "zh-Hans", StringComparison.OrdinalIgnoreCase))
        {
            return "zh-CN";
        }

        if (string.Equals(trimmed, "zh-Hant", StringComparison.OrdinalIgnoreCase))
        {
            return "zh-TW";
        }

        return trimmed;
    }

    private static string ToHex(Color color) => $"#{color.R:X2}{color.G:X2}{color.B:X2}";

    private static bool SameColor(Color first, Color second) =>
        first.R == second.R && first.G == second.G && first.B == second.B;

    private static void BackupCorruptFile(string path)
    {
        try
        {
            var fullPath = Path.GetFullPath(path);
            var directory = Path.GetDirectoryName(fullPath);
            if (directory is null)
            {
                return;
            }

            var fileName = Path.GetFileName(fullPath);
            var timestamp = DateTime.Now.ToString("yyyyMMdd-HHmmssfff", CultureInfo.InvariantCulture);
            var backupPath = Path.Combine(directory, $"{fileName}.corrupt-{timestamp}.bak");
            var suffix = 1;
            while (File.Exists(backupPath))
            {
                backupPath = Path.Combine(directory, $"{fileName}.corrupt-{timestamp}-{suffix++}.bak");
            }

            File.Move(fullPath, backupPath);
        }
        catch
        {
        }
    }

    private sealed class SettingsDto
    {
        public int SchemaVersion { get; set; }

        public string? Theme { get; set; }

        public string?[]? History { get; set; }

        public bool MinimizeToTray { get; set; }

        public string? Language { get; set; }

        public bool SilentStartup { get; set; }

        public string?[]? HomeColorFormats { get; set; }

        public string?[]? CustomColorFormats { get; set; }

        public string? AccentColor { get; set; }
    }
}
