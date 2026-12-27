using System.IO;
using ColorPicker.App.Services;

namespace ColorPicker.App.Tests;

public class LanguageServiceTests : IDisposable
{
    private readonly string _directory = Path.Combine(
        Path.GetTempPath(),
        "ColorPicker.Tests",
        Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        try
        {
            if (Directory.Exists(_directory))
            {
                Directory.Delete(_directory, recursive: true);
            }
        }
        catch
        {
        }
    }

    [Fact]
    public void Initialize_CreatesThreeLanguageFilesUnderConfigLanguageFolder()
    {
        var service = new LanguageService();

        service.Initialize("zh-CN", _directory);

        Assert.True(File.Exists(Path.Combine(_directory, "zh-CN.json")));
        Assert.True(File.Exists(Path.Combine(_directory, "zh-TW.json")));
        Assert.True(File.Exists(Path.Combine(_directory, "en.json")));
        Assert.Equal("颜色选取器", service["AppTitle"]);
        Assert.Equal(["zh-CN", "zh-TW", "en"], service.AvailableLanguages.Select(item => item.Code));
        Assert.Equal(
            ["简体中文", "繁體中文", "English"],
            service.AvailableLanguages.Select(item => item.DisplayName));
    }

    [Fact]
    public void SetLanguage_SwitchesTextsAndRaisesLanguageChanged()
    {
        var service = new LanguageService();
        service.Initialize("zh-CN", _directory);
        var raised = 0;
        service.LanguageChanged += (_, _) => raised++;

        service.SetLanguage("en");

        Assert.Equal("Color Picker", service["AppTitle"]);
        Assert.Equal(1, raised);

        service.SetLanguage("zh-TW");

        Assert.Equal("顏色選取器", service["AppTitle"]);
        Assert.Equal(2, raised);
    }

    [Fact]
    public void SetLanguage_LoadsTraditionalChineseWording()
    {
        var service = new LanguageService();
        service.Initialize("zh-CN", _directory);

        service.SetLanguage("zh-TW");

        Assert.Equal("滴管取色快速鍵", service["ShortcutLabel"]);
        Assert.Equal("相關連結", service["Links"]);
        Assert.Equal("開機時自動啟動", service["StartupLabel"]);
        Assert.Equal("螢幕取色", service["CaptureOverlayTitle"]);
    }

    [Fact]
    public void BuiltInLanguages_IncludeHomeColorFormatTexts()
    {
        var service = new LanguageService();
        service.Initialize("zh-CN", _directory);

        Assert.Equal("主页展示颜色格式", service["HomeFormatsLabel"]);
        Assert.Equal("已选 {0}/{1}", service["HomeFormatsCountFormat"]);
        Assert.Equal("请选择 3 个颜色格式后再保存", service["HomeFormatsRequired"]);

        service.SetLanguage("zh-TW");
        Assert.Equal("主頁顯示色彩格式", service["HomeFormatsLabel"]);
        Assert.Equal("儲存", service["Save"]);
        Assert.Equal("重設", service["Reset"]);

        service.SetLanguage("en");
        Assert.Equal("Home color formats", service["HomeFormatsLabel"]);
        Assert.Equal("Select 3 color formats before saving", service["HomeFormatsRequired"]);
        Assert.Equal("Copy OKLCH", service["CopyOklch"]);
    }

    [Fact]
    public void Initialize_ReadsUserOverridesFromLanguageFile()
    {
        var service = new LanguageService();
        service.Initialize("en", _directory);
        var path = Path.Combine(_directory, "en.json");
        var json = File.ReadAllText(path).Replace("\"Color Picker\"", "\"My Picker\"");
        File.WriteAllText(path, json);

        var reloaded = new LanguageService();
        reloaded.Initialize("en", _directory);

        Assert.Equal("My Picker", reloaded["AppTitle"]);
        Assert.Equal("Settings", reloaded["SettingsTitle"]);
    }

    [Fact]
    public void Initialize_FillsMissingKeysFromBuiltInTextsOfSameLanguage()
    {
        Directory.CreateDirectory(_directory);
        File.WriteAllText(
            Path.Combine(_directory, "en.json"),
            "{\"LanguageName\":\"English\",\"AppTitle\":\"My Picker\"}");

        var service = new LanguageService();
        service.Initialize("en", _directory);

        Assert.Equal("My Picker", service["AppTitle"]);
        Assert.Equal("Minimize to tray on close", service["TrayLabel"]);
        Assert.Equal(
            "When on, Start with Windows launches silently to the tray without opening a window",
            service["TraySilentHint"]);
    }

    [Fact]
    public void Refresh_DiscoversNewLanguageFileAndFallsBackForMissingKeys()
    {
        var service = new LanguageService();
        service.Initialize("zh-CN", _directory);
        File.WriteAllText(
            Path.Combine(_directory, "ja.json"),
            "{\"LanguageName\":\"日本語\",\"AppTitle\":\"カラーピッカー\"}");

        service.Refresh();

        var japanese = Assert.Single(
            service.AvailableLanguages,
            item => item.Code == "ja");
        Assert.Equal("日本語", japanese.DisplayName);

        service.SetLanguage("ja");
        Assert.Equal("カラーピッカー", service["AppTitle"]);
        Assert.Equal("设置", service["SettingsTitle"]);
    }

    [Fact]
    public void Initialize_RenamesLegacyChineseLanguageFiles()
    {
        Directory.CreateDirectory(_directory);
        File.WriteAllText(Path.Combine(_directory, "zh-Hans.json"), "{\"LanguageName\":\"简体中文\"}");
        File.WriteAllText(Path.Combine(_directory, "zh-Hant.json"), "{\"LanguageName\":\"繁體中文\"}");

        var service = new LanguageService();
        service.Initialize("zh-CN", _directory);

        Assert.True(File.Exists(Path.Combine(_directory, "zh-CN.json")));
        Assert.True(File.Exists(Path.Combine(_directory, "zh-TW.json")));
        Assert.False(File.Exists(Path.Combine(_directory, "zh-Hans.json")));
        Assert.False(File.Exists(Path.Combine(_directory, "zh-Hant.json")));
    }

    [Fact]
    public void DefaultLanguageDirectory_IsConfigLanguageNextToExecutable()
    {
        var executablePath = Environment.ProcessPath;
        var expectedDirectory = !string.IsNullOrWhiteSpace(executablePath)
            ? Path.GetDirectoryName(executablePath)!
            : AppContext.BaseDirectory;

        Assert.Equal(
            Path.Combine(expectedDirectory, "Config", "Language"),
            LanguageService.DefaultLanguageDirectory);
    }
}
