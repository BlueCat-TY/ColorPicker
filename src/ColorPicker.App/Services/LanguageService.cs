using System.ComponentModel;
using System.Globalization;
using System.IO;
using System.Text.Encodings.Web;
using System.Text.Json;

namespace ColorPicker.App.Services;

public sealed class LanguageService : INotifyPropertyChanged
{
    public const string DefaultLanguageCode = "zh-CN";
    public const string DisplayNameKey = "LanguageName";

    private static readonly string[] PreferredOrder = ["zh-CN", "zh-TW", "en"];
    private static readonly string[] LegacyFileNames = ["zh-Hans.json", "zh-Hant.json"];

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    private static readonly IReadOnlyDictionary<string, string> FileNames =
        new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["zh-CN"] = "zh-CN.json",
            ["zh-TW"] = "zh-TW.json",
            ["en"] = "en.json"
        };

    private static readonly IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>> BuiltInTexts =
        new Dictionary<string, IReadOnlyDictionary<string, string>>(StringComparer.OrdinalIgnoreCase)
        {
            ["zh-CN"] = new Dictionary<string, string>
            {
                [DisplayNameKey] = "简体中文",
                ["AppTitle"] = "颜色选取器",
                ["SettingsTitle"] = "设置",
                ["BackToPicker"] = "返回取色器",
                ["PinWindow"] = "窗口置顶",
                ["UnpinWindow"] = "取消窗口置顶",
                ["ThemeToLight"] = "切换浅色模式",
                ["ThemeToDark"] = "切换深色模式",
                ["SettingsTooltip"] = "设置",
                ["Minimize"] = "最小化",
                ["Close"] = "关闭",
                ["CurrentColor"] = "当前颜色",
                ["ClearCurrentColor"] = "清空当前颜色",
                ["PickColor"] = "吸取颜色",
                ["ShadeLabel"] = "色阶",
                ["ShadeCount"] = "20档",
                ["DragToSelect"] = "拖动选择",
                ["ShadeRailName"] = "连续色阶，20 个取色位置，三角标记为基准色",
                ["CopyHex"] = "复制 HEX",
                ["CopyRgb"] = "复制 RGB",
                ["CopyHsl"] = "复制 HSL",
                ["Copied"] = "已复制",
                ["Copy"] = "复制",
                ["HistoryColors"] = "历史颜色",
                ["CaptureOverlayTitle"] = "屏幕取色",
                ["WheelHint"] = "滚轮缩放",
                ["ArrowHint"] = "方向键逐像素微调",
                ["CaptureFailedMessage"] = "屏幕取色失败。\n\n{0}",
                ["LanguageLabel"] = "语言",
                ["ThemeLabel"] = "主题",
                ["FollowSystem"] = "跟随系统",
                ["LightTheme"] = "浅色",
                ["DarkTheme"] = "深色",
                ["ShortcutLabel"] = "吸管取色快捷键",
                ["ClickToModifyShortcut"] = "点击修改快捷键",
                ["ModifyShortcutName"] = "修改吸管取色快捷键",
                ["HistoryCountFormat"] = "· {0}条",
                ["Clear"] = "清空",
                ["StartupLabel"] = "开机自启",
                ["TrayLabel"] = "关闭时最小化到托盘",
                ["TraySilentHint"] = "开启后，开机自启会静默启动到托盘，不弹出窗口",
                ["About"] = "关于",
                ["VersionFormat"] = "版本 {0}",
                ["Links"] = "友情链接",
                ["FontLicenseTooltip"] = "查看 JetBrains Mono 字体许可",
                ["FontLicense"] = "字体许可",
                ["IconLicenseTooltip"] = "查看 Lucide 图标许可",
                ["IconLicense"] = "图标许可",
                ["ShortcutCapturePrompt"] = "请按下新的快捷键，点击取消",
                ["ShortcutClickGlobal"] = "点击修改快捷键（全局生效）",
                ["ShortcutOccupied"] = "全局快捷键被占用，当前仅在窗口内生效；可点击更换",
                ["ShortcutNeedsCombo"] = "需组合键",
                ["ShortcutNeedsComboTooltip"] = "全局快捷键需要搭配 Ctrl、Alt、Shift 或 Win 键",
                ["ShortcutSaveFailed"] = "无法保存快捷键，请重试",
                ["FontLicenseDialogTitle"] = "JetBrains Mono 字体许可",
                ["FontLicenseMissing"] = "未能读取字体许可文件。",
                ["IconLicenseDialogTitle"] = "Lucide 图标许可",
                ["IconLicenseMissing"] = "未能读取图标许可文件。",
                ["TrayShow"] = "显示主窗口",
                ["TrayExit"] = "退出"
            },
            ["zh-TW"] = new Dictionary<string, string>
            {
                [DisplayNameKey] = "繁體中文",
                ["AppTitle"] = "顏色選取器",
                ["SettingsTitle"] = "設定",
                ["BackToPicker"] = "返回取色器",
                ["PinWindow"] = "視窗置頂",
                ["UnpinWindow"] = "取消視窗置頂",
                ["ThemeToLight"] = "切換為淺色模式",
                ["ThemeToDark"] = "切換為深色模式",
                ["SettingsTooltip"] = "設定",
                ["Minimize"] = "最小化",
                ["Close"] = "關閉",
                ["CurrentColor"] = "目前顏色",
                ["ClearCurrentColor"] = "清除目前顏色",
                ["PickColor"] = "吸取顏色",
                ["ShadeLabel"] = "色階",
                ["ShadeCount"] = "20 階",
                ["DragToSelect"] = "拖曳選取",
                ["ShadeRailName"] = "連續色階，共 20 個取色位置，三角形標記代表基準色",
                ["CopyHex"] = "複製 HEX",
                ["CopyRgb"] = "複製 RGB",
                ["CopyHsl"] = "複製 HSL",
                ["Copied"] = "已複製",
                ["Copy"] = "複製",
                ["HistoryColors"] = "歷史顏色",
                ["CaptureOverlayTitle"] = "螢幕取色",
                ["WheelHint"] = "滾輪縮放",
                ["ArrowHint"] = "方向鍵逐像素微調",
                ["CaptureFailedMessage"] = "螢幕取色失敗。\n\n{0}",
                ["LanguageLabel"] = "語言",
                ["ThemeLabel"] = "主題",
                ["FollowSystem"] = "跟隨系統",
                ["LightTheme"] = "淺色",
                ["DarkTheme"] = "深色",
                ["ShortcutLabel"] = "滴管取色快速鍵",
                ["ClickToModifyShortcut"] = "點擊以變更快速鍵",
                ["ModifyShortcutName"] = "變更滴管取色快速鍵",
                ["HistoryCountFormat"] = "· {0} 筆",
                ["Clear"] = "清除",
                ["StartupLabel"] = "開機時自動啟動",
                ["TrayLabel"] = "關閉時最小化至系統匣",
                ["TraySilentHint"] = "開啟後，開機時自動啟動會靜默啟動至系統匣，不彈出視窗",
                ["About"] = "關於",
                ["VersionFormat"] = "版本 {0}",
                ["Links"] = "相關連結",
                ["FontLicenseTooltip"] = "檢視 JetBrains Mono 字型授權",
                ["FontLicense"] = "字型授權",
                ["IconLicenseTooltip"] = "檢視 Lucide 圖示授權",
                ["IconLicense"] = "圖示授權",
                ["ShortcutCapturePrompt"] = "請按下新的快速鍵，或點擊以取消",
                ["ShortcutClickGlobal"] = "點擊以變更快速鍵（全域生效）",
                ["ShortcutOccupied"] = "全域快速鍵已被佔用，目前僅在視窗內有效；點擊即可更換",
                ["ShortcutNeedsCombo"] = "需組合鍵",
                ["ShortcutNeedsComboTooltip"] = "全域快速鍵需搭配 Ctrl、Alt、Shift 或 Win 鍵",
                ["ShortcutSaveFailed"] = "無法儲存快速鍵，請再試一次",
                ["FontLicenseDialogTitle"] = "JetBrains Mono 字型授權",
                ["FontLicenseMissing"] = "無法讀取字型授權檔案。",
                ["IconLicenseDialogTitle"] = "Lucide 圖示授權",
                ["IconLicenseMissing"] = "無法讀取圖示授權檔案。",
                ["TrayShow"] = "顯示主視窗",
                ["TrayExit"] = "結束"
            },
            ["en"] = new Dictionary<string, string>
            {
                [DisplayNameKey] = "English",
                ["AppTitle"] = "Color Picker",
                ["SettingsTitle"] = "Settings",
                ["BackToPicker"] = "Back to picker",
                ["PinWindow"] = "Pin window",
                ["UnpinWindow"] = "Unpin window",
                ["ThemeToLight"] = "Switch to light mode",
                ["ThemeToDark"] = "Switch to dark mode",
                ["SettingsTooltip"] = "Settings",
                ["Minimize"] = "Minimize",
                ["Close"] = "Close",
                ["CurrentColor"] = "Current color",
                ["ClearCurrentColor"] = "Clear current color",
                ["PickColor"] = "Pick color",
                ["ShadeLabel"] = "Shades",
                ["ShadeCount"] = "20 steps",
                ["DragToSelect"] = "Drag to select",
                ["ShadeRailName"] = "Continuous shade scale with 20 color positions; the triangle marks the base color",
                ["CopyHex"] = "Copy HEX",
                ["CopyRgb"] = "Copy RGB",
                ["CopyHsl"] = "Copy HSL",
                ["Copied"] = "Copied",
                ["Copy"] = "Copy",
                ["HistoryColors"] = "History",
                ["CaptureOverlayTitle"] = "Screen capture",
                ["WheelHint"] = "Scroll to zoom",
                ["ArrowHint"] = "Arrow keys move 1 px",
                ["CaptureFailedMessage"] = "Screen capture failed.\n\n{0}",
                ["LanguageLabel"] = "Language",
                ["ThemeLabel"] = "Theme",
                ["FollowSystem"] = "System",
                ["LightTheme"] = "Light",
                ["DarkTheme"] = "Dark",
                ["ShortcutLabel"] = "Eyedropper shortcut",
                ["ClickToModifyShortcut"] = "Click to change shortcut",
                ["ModifyShortcutName"] = "Change eyedropper shortcut",
                ["HistoryCountFormat"] = "· {0} items",
                ["Clear"] = "Clear",
                ["StartupLabel"] = "Start with Windows",
                ["TrayLabel"] = "Minimize to tray on close",
                ["TraySilentHint"] = "When on, Start with Windows launches silently to the tray without opening a window",
                ["About"] = "About",
                ["VersionFormat"] = "Version {0}",
                ["Links"] = "Links",
                ["FontLicenseTooltip"] = "View JetBrains Mono font license",
                ["FontLicense"] = "Font license",
                ["IconLicenseTooltip"] = "View Lucide icon license",
                ["IconLicense"] = "Icon license",
                ["ShortcutCapturePrompt"] = "Press a new shortcut, or click to cancel",
                ["ShortcutClickGlobal"] = "Click to change shortcut (global)",
                ["ShortcutOccupied"] = "Global shortcut is in use; active only while the window is focused. Click to change",
                ["ShortcutNeedsCombo"] = "Combo required",
                ["ShortcutNeedsComboTooltip"] = "Global shortcuts require Ctrl, Alt, Shift, or Win",
                ["ShortcutSaveFailed"] = "Could not save the shortcut. Please try again.",
                ["FontLicenseDialogTitle"] = "JetBrains Mono Font License",
                ["FontLicenseMissing"] = "Could not read the font license file.",
                ["IconLicenseDialogTitle"] = "Lucide Icon License",
                ["IconLicenseMissing"] = "Could not read the icon license file.",
                ["TrayShow"] = "Show window",
                ["TrayExit"] = "Exit"
            }
        };

    private readonly Dictionary<string, IReadOnlyDictionary<string, string>> _available =
        new(StringComparer.OrdinalIgnoreCase);
    private IReadOnlyList<LanguageOption> _options = [];
    private IReadOnlyDictionary<string, string> _texts =
        BuiltInTexts[DefaultLanguageCode];
    private string _currentLanguageCode = DefaultLanguageCode;
    private string _languageDirectory = DefaultLanguageDirectory;

    public static LanguageService Instance { get; } = new();

    public event PropertyChangedEventHandler? PropertyChanged;

    public event EventHandler? LanguageChanged;

    public string CurrentLanguageCode => _currentLanguageCode;

    public IReadOnlyList<LanguageOption> AvailableLanguages => _options;

    public string this[string key] => Get(key);

    public static string DefaultLanguageDirectory
    {
        get
        {
            var executablePath = Environment.ProcessPath;
            var directory = !string.IsNullOrWhiteSpace(executablePath)
                ? Path.GetDirectoryName(executablePath)
                : null;
            return Path.Combine(directory ?? AppContext.BaseDirectory, "Config", "Language");
        }
    }

    public static void Initialize(string languageCode) =>
        Instance.Initialize(languageCode, DefaultLanguageDirectory);

    internal void Initialize(string languageCode, string languageDirectory)
    {
        _languageDirectory = Path.GetFullPath(languageDirectory);
        EnsureLanguageFiles(_languageDirectory);
        ReloadAvailableLanguages();
        var code = ResolveLanguageCode(languageCode);
        _currentLanguageCode = code;
        _texts = GetTexts(code);
    }

    public void Refresh()
    {
        EnsureLanguageFiles(_languageDirectory);
        ReloadAvailableLanguages();
        var resolved = ResolveLanguageCode(_currentLanguageCode);
        var changed = !string.Equals(resolved, _currentLanguageCode, StringComparison.OrdinalIgnoreCase);
        _currentLanguageCode = resolved;
        _texts = GetTexts(resolved);
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(string.Empty));
        if (changed)
        {
            LanguageChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    public void SetLanguage(string languageCode)
    {
        if (string.IsNullOrWhiteSpace(languageCode))
        {
            return;
        }

        var resolved = ResolveLanguageCode(languageCode);
        if (string.Equals(resolved, _currentLanguageCode, StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        _currentLanguageCode = resolved;
        _texts = GetTexts(resolved);
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(string.Empty));
        LanguageChanged?.Invoke(this, EventArgs.Empty);
    }

    public string Get(string key)
    {
        if (_texts.TryGetValue(key, out var value))
        {
            return value;
        }

        if (BuiltInTexts[DefaultLanguageCode].TryGetValue(key, out var fallback))
        {
            return fallback;
        }

        return key;
    }

    public string Format(string key, params object[] args) =>
        string.Format(CultureInfo.CurrentCulture, Get(key), args);

    private void ReloadAvailableLanguages()
    {
        _available.Clear();
        var options = new Dictionary<string, LanguageOption>(StringComparer.OrdinalIgnoreCase);

        if (Directory.Exists(_languageDirectory))
        {
            foreach (var path in Directory.EnumerateFiles(_languageDirectory, "*.json"))
            {
                var fileName = Path.GetFileName(path);
                if (LegacyFileNames.Contains(fileName, StringComparer.OrdinalIgnoreCase))
                {
                    continue;
                }

                var code = Path.GetFileNameWithoutExtension(path);
                var texts = LoadTextsFromFile(path);
                if (texts is null)
                {
                    continue;
                }

                if (BuiltInTexts.TryGetValue(code, out var builtIn))
                {
                    var merged = new Dictionary<string, string>(texts);
                    foreach (var pair in builtIn)
                    {
                        merged.TryAdd(pair.Key, pair.Value);
                    }

                    texts = merged;
                }

                _available[code] = texts;
                var displayName = texts.TryGetValue(DisplayNameKey, out var name) &&
                                  !string.IsNullOrWhiteSpace(name)
                    ? name
                    : code;
                options[code] = new LanguageOption(code, displayName);
            }
        }

        foreach (var pair in BuiltInTexts)
        {
            if (_available.ContainsKey(pair.Key))
            {
                continue;
            }

            _available[pair.Key] = pair.Value;
            options[pair.Key] = new LanguageOption(pair.Key, pair.Value[DisplayNameKey]);
        }

        _options = options.Values
            .OrderBy(option => PreferredOrderIndex(option.Code))
            .ThenBy(option => option.DisplayName, StringComparer.OrdinalIgnoreCase)
            .ToArray();
    }

    private static int PreferredOrderIndex(string code)
    {
        for (var i = 0; i < PreferredOrder.Length; i++)
        {
            if (string.Equals(PreferredOrder[i], code, StringComparison.OrdinalIgnoreCase))
            {
                return i;
            }
        }

        return PreferredOrder.Length;
    }

    private string ResolveLanguageCode(string? languageCode)
    {
        if (!string.IsNullOrWhiteSpace(languageCode))
        {
            if (_available.ContainsKey(languageCode))
            {
                return _options.First(option =>
                    string.Equals(option.Code, languageCode, StringComparison.OrdinalIgnoreCase)).Code;
            }

            var legacy = languageCode switch
            {
                "zh-Hans" => "zh-CN",
                "zh-Hant" => "zh-TW",
                _ => null
            };
            if (legacy is not null && _available.ContainsKey(legacy))
            {
                return legacy;
            }
        }

        if (_available.ContainsKey(DefaultLanguageCode))
        {
            return DefaultLanguageCode;
        }

        return _options.Count > 0 ? _options[0].Code : DefaultLanguageCode;
    }

    private IReadOnlyDictionary<string, string> GetTexts(string code)
    {
        if (_available.TryGetValue(code, out var texts))
        {
            return texts;
        }

        return BuiltInTexts[DefaultLanguageCode];
    }

    private static void EnsureLanguageFiles(string directory)
    {
        try
        {
            Directory.CreateDirectory(directory);
            TryRenameLegacyFile(directory, "zh-Hans.json", "zh-CN.json");
            TryRenameLegacyFile(directory, "zh-Hant.json", "zh-TW.json");

            foreach (var pair in BuiltInTexts)
            {
                var path = Path.Combine(directory, FileNames[pair.Key]);
                if (File.Exists(path))
                {
                    continue;
                }

                File.WriteAllText(
                    path,
                    JsonSerializer.Serialize(pair.Value, JsonOptions),
                    new System.Text.UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
            }
        }
        catch (IOException)
        {
        }
        catch (UnauthorizedAccessException)
        {
        }
    }

    private static void TryRenameLegacyFile(string directory, string legacyName, string newName)
    {
        try
        {
            var legacyPath = Path.Combine(directory, legacyName);
            var newPath = Path.Combine(directory, newName);
            if (File.Exists(legacyPath) && !File.Exists(newPath))
            {
                File.Move(legacyPath, newPath);
            }
        }
        catch (IOException)
        {
        }
        catch (UnauthorizedAccessException)
        {
        }
    }

    private static IReadOnlyDictionary<string, string>? LoadTextsFromFile(string path)
    {
        try
        {
            var json = File.ReadAllText(path);
            var loaded = JsonSerializer.Deserialize<Dictionary<string, string>>(json, JsonOptions);
            if (loaded is null)
            {
                return null;
            }

            var texts = new Dictionary<string, string>();
            foreach (var pair in loaded)
            {
                if (!string.IsNullOrWhiteSpace(pair.Value))
                {
                    texts[pair.Key] = pair.Value;
                }
            }

            return texts;
        }
        catch (JsonException)
        {
            return null;
        }
        catch (IOException)
        {
            return null;
        }
        catch (UnauthorizedAccessException)
        {
            return null;
        }
    }

    public sealed record LanguageOption(string Code, string DisplayName)
    {
        public override string ToString() => DisplayName;
    }
}
