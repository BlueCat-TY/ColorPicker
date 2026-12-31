using System.IO;
using System.Text.Json;
using System.Windows.Media;
using ColorPicker.App.Models;
using ColorPicker.App.Services;

namespace ColorPicker.App.Tests;

public class SettingsStoreTests : IDisposable
{
    private readonly string _directory = Path.Combine(
        Path.GetTempPath(),
        "ColorPicker.Tests",
        Guid.NewGuid().ToString("N"));

    public SettingsStoreTests()
    {
        Directory.CreateDirectory(_directory);
    }

    private string SettingsPath => Path.Combine(_directory, "settings.json");

    [Fact]
    public void Load_MissingFile_ReturnsDefaultThemeAndEmptyHistory()
    {
        var settings = SettingsStore.Load(SettingsPath);

        Assert.Equal(AppTheme.System, settings.Theme);
        Assert.Empty(settings.History);
    }

    [Fact]
    public void Initialize_WritesDefaultSettingsFileOnFirstRun()
    {
        SettingsStore.Initialize(SettingsPath);

        Assert.True(File.Exists(SettingsPath));
        using (var document = JsonDocument.Parse(File.ReadAllText(SettingsPath)))
        {
            var root = document.RootElement;
            Assert.Equal(1, root.GetProperty("schemaVersion").GetInt32());
            Assert.Equal("system", root.GetProperty("theme").GetString());
            Assert.Equal(0, root.GetProperty("history").GetArrayLength());
        }
    }
    [Fact]
    public void DefaultSettingsPath_IsSettingsJsonUnderConfigFolder()
    {
        var executablePath = Environment.ProcessPath;
        var expectedDirectory = !string.IsNullOrWhiteSpace(executablePath)
            ? Path.GetDirectoryName(executablePath)!
            : AppContext.BaseDirectory;

        Assert.Equal(
            Path.Combine(expectedDirectory, "Config", "settings.json"),
            SettingsStore.DefaultSettingsPath);
    }

    [Fact]
    public void SaveAndLoad_RoundTripsSchemaThemeAndHistory()
    {
        var history = new[]
        {
            Color.FromRgb(0x31, 0xC4, 0x8D),
            Color.FromRgb(0x21, 0xB8, 0xAD)
        };

        SettingsStore.Save(new AppSettings(AppTheme.Dark, history), SettingsPath);

        using (var document = JsonDocument.Parse(File.ReadAllText(SettingsPath)))
        {
            var root = document.RootElement;
            Assert.Equal(1, root.GetProperty("schemaVersion").GetInt32());
            Assert.Equal("dark", root.GetProperty("theme").GetString());
            Assert.Equal(
                new[] { "#31C48D", "#21B8AD" },
                root.GetProperty("history").EnumerateArray().Select(item => item.GetString()).ToArray());
        }

        var loaded = SettingsStore.Load(SettingsPath);
        Assert.Equal(AppTheme.Dark, loaded.Theme);
        Assert.Equal(history, loaded.History);
    }

    [Fact]
    public void Load_EmptyHistory_PreservesEmptyArrayAndParsesThemeCaseInsensitively()
    {
        File.WriteAllText(
            SettingsPath,
            "{\"schemaVersion\":1,\"theme\":\"LiGhT\",\"history\":[]}");

        var settings = SettingsStore.Load(SettingsPath);

        Assert.Equal(AppTheme.Light, settings.Theme);
        Assert.Empty(settings.History);
    }

    [Fact]
    public void Load_InvalidHistoryItems_FiltersDeduplicatesAndCapsAtEleven()
    {
        var history = new List<string>
        {
            "#000000",
            "000001",
            "#000001",
            "#12345",
            "#GGGGGG",
            "rgb(0, 0, 0)"
        };
        for (var index = 2; index < 16; index++)
        {
            history.Add($"#{index:X6}");
        }

        File.WriteAllText(
            SettingsPath,
            JsonSerializer.Serialize(new
            {
                schemaVersion = 1,
                theme = "light",
                history
            }));

        var settings = SettingsStore.Load(SettingsPath);

        Assert.Equal(11, settings.History.Count);
        Assert.Equal(
            Enumerable.Range(0, 11).Select(index => Color.FromRgb(0, 0, (byte)index)),
            settings.History);
    }

    [Theory]
    [InlineData("{not-json")]
    [InlineData("{\"schemaVersion\":2,\"theme\":\"dark\",\"history\":[]}")]
    [InlineData("{\"schemaVersion\":1,\"theme\":\"blue\",\"history\":[]}")]
    [InlineData("{\"schemaVersion\":1,\"theme\":\"dark\",\"history\":null}")]
    public void Load_CorruptOrInvalidFile_BacksUpAndUsesDefaults(string content)
    {
        File.WriteAllText(SettingsPath, content);

        var settings = SettingsStore.Load(SettingsPath);

        Assert.Equal(AppTheme.System, settings.Theme);
        Assert.Empty(settings.History);
        Assert.False(File.Exists(SettingsPath));

        var backupPath = Assert.Single(
            Directory.GetFiles(_directory, "settings.json.corrupt-*.bak"));
        Assert.Equal(content, File.ReadAllText(backupPath));
    }

    [Fact]
    public void Save_NormalizesHistoryAndReplacesFileWithoutTemporaryResidue()
    {
        var history = Enumerable.Range(0, 13)
            .Select(index => Color.FromRgb((byte)index, 0, 0))
            .Prepend(Color.FromRgb(0, 0, 0))
            .ToArray();

        SettingsStore.Save(new AppSettings(AppTheme.Light, history), SettingsPath);
        SettingsStore.Save(
            new AppSettings(AppTheme.Dark, [Color.FromRgb(0x21, 0xB8, 0xAD)]),
            SettingsPath);

        var loaded = SettingsStore.Load(SettingsPath);
        Assert.Equal(AppTheme.Dark, loaded.Theme);
        Assert.Equal([Color.FromRgb(0x21, 0xB8, 0xAD)], loaded.History);
        Assert.DoesNotContain(Directory.GetFiles(_directory), path => path.EndsWith(".tmp", StringComparison.OrdinalIgnoreCase));

        SettingsStore.Save(new AppSettings(AppTheme.Light, history), SettingsPath);
        loaded = SettingsStore.Load(SettingsPath);
        Assert.Equal(11, loaded.History.Count);
        Assert.Equal(Color.FromRgb(0, 0, 0), loaded.History[0]);
        Assert.Equal(Color.FromRgb(1, 0, 0), loaded.History[1]);
    }

    [Fact]
    public void InitializedStore_PersistsThemeAndHistoryUpdates()
    {
        SettingsStore.Initialize(SettingsPath);

        SettingsStore.UpdateTheme(AppTheme.Dark);
        SettingsStore.UpdateHistory([Color.FromRgb(0x21, 0xB8, 0xAD)]);

        var loaded = SettingsStore.Load(SettingsPath);
        Assert.Equal(AppTheme.Dark, loaded.Theme);
        Assert.Equal([Color.FromRgb(0x21, 0xB8, 0xAD)], loaded.History);
        Assert.Equal(AppTheme.Dark, SettingsStore.Current.Theme);
        Assert.Equal([Color.FromRgb(0x21, 0xB8, 0xAD)], SettingsStore.Current.History);
    }

    [Fact]
    public void Load_LegacyFileWithoutMinimizeToTray_DefaultsToFalse()
    {
        File.WriteAllText(
            SettingsPath,
            "{\"schemaVersion\":1,\"theme\":\"dark\",\"history\":[\"#000000\"]}");

        var settings = SettingsStore.Load(SettingsPath);

        Assert.Equal(AppTheme.Dark, settings.Theme);
        Assert.False(settings.MinimizeToTray);
        Assert.False(settings.SilentStartup);
        Assert.Equal("zh-CN", settings.Language);
    }

    [Fact]
    public void SaveAndLoad_RoundTripsMinimizeToTray()
    {
        SettingsStore.Save(new AppSettings(AppTheme.Light, [Color.FromRgb(0, 0, 0)], true), SettingsPath);

        using (var document = JsonDocument.Parse(File.ReadAllText(SettingsPath)))
        {
            Assert.True(document.RootElement.GetProperty("minimizeToTray").GetBoolean());
        }

        var loaded = SettingsStore.Load(SettingsPath);
        Assert.True(loaded.MinimizeToTray);
    }

    [Fact]
    public void InitializedStore_PersistsMinimizeToTrayUpdates()
    {
        SettingsStore.Initialize(SettingsPath);
        Assert.False(SettingsStore.Current.MinimizeToTray);

        SettingsStore.UpdateMinimizeToTray(true);
        Assert.True(SettingsStore.Current.MinimizeToTray);
        Assert.True(SettingsStore.Load(SettingsPath).MinimizeToTray);

        SettingsStore.UpdateMinimizeToTray(false);
        Assert.False(SettingsStore.Load(SettingsPath).MinimizeToTray);
    }

    [Fact]
    public void SaveAndLoad_RoundTripsSilentStartupIndependentlyFromMinimizeToTray()
    {
        SettingsStore.Save(
            new AppSettings(AppTheme.Light, [], false, "zh-CN", true),
            SettingsPath);

        using (var document = JsonDocument.Parse(File.ReadAllText(SettingsPath)))
        {
            var root = document.RootElement;
            Assert.True(root.GetProperty("silentStartup").GetBoolean());
            Assert.False(root.GetProperty("minimizeToTray").GetBoolean());
        }

        var loaded = SettingsStore.Load(SettingsPath);
        Assert.True(loaded.SilentStartup);
        Assert.False(loaded.MinimizeToTray);
    }

    [Fact]
    public void InitializedStore_PersistsSilentStartupUpdatesIndependently()
    {
        SettingsStore.Initialize(SettingsPath);
        Assert.False(SettingsStore.Current.SilentStartup);
        Assert.False(SettingsStore.Current.MinimizeToTray);

        SettingsStore.UpdateSilentStartup(true);
        Assert.True(SettingsStore.Current.SilentStartup);
        Assert.False(SettingsStore.Current.MinimizeToTray);
        var saved = SettingsStore.Load(SettingsPath);
        Assert.True(saved.SilentStartup);
        Assert.False(saved.MinimizeToTray);

        SettingsStore.UpdateMinimizeToTray(true);
        SettingsStore.UpdateSilentStartup(false);
        saved = SettingsStore.Load(SettingsPath);
        Assert.False(saved.SilentStartup);
        Assert.True(saved.MinimizeToTray);
    }

    [Fact]
    public void SaveAndLoad_RoundTripsLanguage()
    {
        SettingsStore.Save(
            new AppSettings(AppTheme.Light, [], false, "en"),
            SettingsPath);

        using (var document = JsonDocument.Parse(File.ReadAllText(SettingsPath)))
        {
            Assert.Equal("en", document.RootElement.GetProperty("language").GetString());
        }

        var loaded = SettingsStore.Load(SettingsPath);
        Assert.Equal("en", loaded.Language);
    }

    [Fact]
    public void InitializedStore_PersistsLanguageUpdates()
    {
        SettingsStore.Initialize(SettingsPath);
        Assert.Equal("zh-CN", SettingsStore.Current.Language);

        SettingsStore.UpdateLanguage("zh-TW");

        Assert.Equal("zh-TW", SettingsStore.Current.Language);
        Assert.Equal("zh-TW", SettingsStore.Load(SettingsPath).Language);
    }

    [Fact]
    public void NormalizeLanguageCode_MapsLegacyCodes()
    {
        Assert.Equal("zh-CN", SettingsStore.NormalizeLanguageCode("zh-Hans"));
        Assert.Equal("zh-TW", SettingsStore.NormalizeLanguageCode("zh-Hant"));
        Assert.Equal("ja", SettingsStore.NormalizeLanguageCode("ja"));
        Assert.Equal("zh-CN", SettingsStore.NormalizeLanguageCode(null));
    }

    [Fact]
    public void Load_LegacyFileWithoutHomeColorFormats_DefaultsToHexRgbHsl()
    {
        File.WriteAllText(
            SettingsPath,
            "{\"schemaVersion\":1,\"theme\":\"dark\",\"history\":[]}");

        var settings = SettingsStore.Load(SettingsPath);

        Assert.Equal(["HEX", "RGB", "HSL"], settings.HomeColorFormats);
    }

    [Fact]
    public void SaveAndLoad_RoundTripsHomeColorFormats()
    {
        SettingsStore.Save(
            new AppSettings(AppTheme.Light, [])
            {
                HomeColorFormats = ["HSL", "CMYK", "OKLCH"]
            },
            SettingsPath);

        using (var document = JsonDocument.Parse(File.ReadAllText(SettingsPath)))
        {
            Assert.Equal(
                new[] { "HSL", "CMYK", "OKLCH" },
                document.RootElement
                    .GetProperty("homeColorFormats")
                    .EnumerateArray()
                    .Select(item => item.GetString())
                    .ToArray());
        }

        var loaded = SettingsStore.Load(SettingsPath);
        Assert.Equal(["HSL", "CMYK", "OKLCH"], loaded.HomeColorFormats);
    }

    [Fact]
    public void Load_InvalidHomeColorFormats_FallsBackToDefaults()
    {
        File.WriteAllText(
            SettingsPath,
            "{\"schemaVersion\":1,\"theme\":\"light\",\"history\":[],\"homeColorFormats\":[\"HEX\",\"NOPE\"]}");

        var settings = SettingsStore.Load(SettingsPath);

        Assert.Equal(ColorFormatCatalog.Defaults, settings.HomeColorFormats);
    }

    [Fact]
    public void InitializedStore_PersistsHomeColorFormatsAndRaisesChanged()
    {
        SettingsStore.Initialize(SettingsPath);
        var raised = 0;
        EventHandler handler = (_, _) => raised++;
        SettingsStore.HomeColorFormatsChanged += handler;
        try
        {
            SettingsStore.UpdateHomeColorFormats(["OKLCH", "HSB", "HEX"]);

            Assert.Equal(["OKLCH", "HSB", "HEX"], SettingsStore.Current.HomeColorFormats);
            Assert.Equal(["OKLCH", "HSB", "HEX"], SettingsStore.Load(SettingsPath).HomeColorFormats);
            Assert.Equal(1, raised);
        }
        finally
        {
            SettingsStore.HomeColorFormatsChanged -= handler;
        }
    }

    [Fact]
    public void UpdateHomeColorFormats_RequiresExactlyThreeValidFormats()
    {
        SettingsStore.Initialize(SettingsPath);

        Assert.Throws<ArgumentException>(() => SettingsStore.UpdateHomeColorFormats(["HEX", "RGB"]));
        Assert.Throws<ArgumentException>(() => SettingsStore.UpdateHomeColorFormats(["HEX", "RGB", "BAD"]));
        Assert.Equal(ColorFormatCatalog.Defaults, SettingsStore.Current.HomeColorFormats);
    }

    [Fact]
    public void SaveAndLoad_RoundTripsCustomColorFormats()
    {
        SettingsStore.Save(
            new AppSettings(AppTheme.Light, [])
            {
                HomeColorFormats = ["HEX", "LAB", "XYZ"],
                CustomColorFormats = ["LAB", "XYZ"]
            },
            SettingsPath);

        using (var document = JsonDocument.Parse(File.ReadAllText(SettingsPath)))
        {
            Assert.Equal(
                new[] { "LAB", "XYZ" },
                document.RootElement
                    .GetProperty("customColorFormats")
                    .EnumerateArray()
                    .Select(item => item.GetString())
                    .ToArray());
        }

        var loaded = SettingsStore.Load(SettingsPath);
        Assert.Equal(["LAB", "XYZ"], loaded.CustomColorFormats);
        Assert.Equal(["HEX", "LAB", "XYZ"], loaded.HomeColorFormats);
    }

    [Fact]
    public void AddCustomColorFormat_RejectsInvalidAndDuplicateEntries()
    {
        SettingsStore.Initialize(SettingsPath);

        Assert.Throws<ArgumentException>(() => SettingsStore.AddCustomColorFormat("HEX"));
        Assert.Throws<ArgumentException>(() => SettingsStore.AddCustomColorFormat("  "));
        Assert.Throws<ArgumentException>(() => SettingsStore.AddCustomColorFormat("ABCDEFGHIJKLMNOPQ"));
        Assert.Throws<ArgumentException>(() => SettingsStore.AddCustomColorFormat("Brand"));

        SettingsStore.AddCustomColorFormat("lab");
        Assert.Equal("LAB", SettingsStore.Current.CustomColorFormats[0]);
        Assert.Throws<ArgumentException>(() => SettingsStore.AddCustomColorFormat("LAB"));
    }

    [Fact]
    public void InitializedStore_AddsAndRemovesCustomColorFormats()
    {
        SettingsStore.Initialize(SettingsPath);
        var customRaised = 0;
        var homeRaised = 0;
        EventHandler customHandler = (_, _) => customRaised++;
        EventHandler homeHandler = (_, _) => homeRaised++;
        SettingsStore.CustomColorFormatsChanged += customHandler;
        SettingsStore.HomeColorFormatsChanged += homeHandler;
        try
        {
            SettingsStore.AddCustomColorFormat("LAB");
            Assert.Equal(["LAB"], SettingsStore.Current.CustomColorFormats);
            Assert.Equal(["LAB"], SettingsStore.Load(SettingsPath).CustomColorFormats);
            Assert.Equal(1, customRaised);
            Assert.Equal(0, homeRaised);

            SettingsStore.UpdateHomeColorFormats(["HEX", "RGB", "LAB"]);
            Assert.Equal(["HEX", "RGB", "LAB"], SettingsStore.Current.HomeColorFormats);
            Assert.Equal(1, homeRaised);

            SettingsStore.RemoveCustomColorFormat("LAB");
            Assert.Empty(SettingsStore.Current.CustomColorFormats);
            Assert.Equal(ColorFormatCatalog.Defaults, SettingsStore.Current.HomeColorFormats);
            Assert.Equal(ColorFormatCatalog.Defaults, SettingsStore.Load(SettingsPath).HomeColorFormats);
            Assert.Equal(2, homeRaised);
            Assert.Equal(2, customRaised);
        }
        finally
        {
            SettingsStore.CustomColorFormatsChanged -= customHandler;
            SettingsStore.HomeColorFormatsChanged -= homeHandler;
        }
    }

    [Theory]
    [InlineData(0, "0 / 11")]
    [InlineData(7, "7 / 11")]
    [InlineData(11, "11 / 11")]
    [InlineData(20, "11 / 11")]
    public void MainWindow_FormatHistoryCount_ReflectsCurrentCount(int count, string expected)
    {
        Assert.Equal(expected, MainWindow.FormatHistoryCount(count));
    }

    [Fact]
    public void ColorState_SetHistory_DeduplicatesAndCapsAtEleven()
    {
        var state = new ColorState();
        var history = Enumerable.Range(0, 13)
            .Select(index => Color.FromRgb(0, (byte)index, 0))
            .Prepend(Color.FromRgb(0, 0, 0))
            .ToArray();

        state.SetHistory(history);

        Assert.Equal(11, state.History.Count);
        Assert.Equal(Color.FromRgb(0, 0, 0), state.History[0]);
        Assert.Equal(Color.FromRgb(0, 1, 0), state.History[1]);
        Assert.Equal(Color.FromRgb(0x80, 0x80, 0x80), state.CurrentColor);
    }

    public void Dispose()
    {
        try
        {
            Directory.Delete(_directory, recursive: true);
        }
        catch
        {
        }
    }
}
