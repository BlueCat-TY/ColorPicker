using System.Windows.Input;
using Microsoft.Win32;

namespace ColorPicker.App.Services;

public readonly record struct ShortcutGesture(Key Key, ModifierKeys Modifiers)
{
    public static ShortcutGesture Default => new(Key.X, ModifierKeys.Control | ModifierKeys.Shift);

    public bool IsGlobalSafe => Modifiers != ModifierKeys.None || IsFunctionKey(Key);

    private static bool IsFunctionKey(Key key) => key >= Key.F1 && key <= Key.F24;

    public string DisplayText => Format(display: true);

    public string StorageText => Format(display: false);

    public bool Matches(Key key, ModifierKeys modifiers) =>
        Key == key && Modifiers == modifiers;

    internal static bool TryParse(string? value, out ShortcutGesture gesture)
    {
        gesture = default;
        if (string.IsNullOrWhiteSpace(value))
        {
            return false;
        }

        var modifiers = ModifierKeys.None;
        var key = Key.None;
        foreach (var token in value.Split('+', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            if (TryParseModifier(token, out var modifier))
            {
                modifiers |= modifier;
                continue;
            }

            if (key != Key.None ||
                !Enum.TryParse(token, ignoreCase: true, out key) ||
                key == Key.None ||
                IsModifierKey(key))
            {
                return false;
            }
        }

        if (key == Key.None)
        {
            return false;
        }

        gesture = new ShortcutGesture(key, modifiers);
        return true;
    }

    internal static bool IsModifierKey(Key key) => key is
        Key.LeftCtrl or Key.RightCtrl or
        Key.LeftAlt or Key.RightAlt or
        Key.LeftShift or Key.RightShift or
        Key.LWin or Key.RWin;

    private string Format(bool display)
    {
        var parts = new List<string>();
        if ((Modifiers & ModifierKeys.Control) != 0)
        {
            parts.Add(display ? "Ctrl" : "Control");
        }

        if ((Modifiers & ModifierKeys.Alt) != 0)
        {
            parts.Add("Alt");
        }

        if ((Modifiers & ModifierKeys.Shift) != 0)
        {
            parts.Add("Shift");
        }

        if ((Modifiers & ModifierKeys.Windows) != 0)
        {
            parts.Add(display ? "Win" : "Windows");
        }

        parts.Add(display ? FormatDisplayKey(Key) : Key.ToString());
        return string.Join(display ? " + " : "+", parts);
    }

    private static bool TryParseModifier(string token, out ModifierKeys modifier)
    {
        if (token.Equals("Ctrl", StringComparison.OrdinalIgnoreCase) ||
            token.Equals("Control", StringComparison.OrdinalIgnoreCase))
        {
            modifier = ModifierKeys.Control;
            return true;
        }

        if (token.Equals("Alt", StringComparison.OrdinalIgnoreCase))
        {
            modifier = ModifierKeys.Alt;
            return true;
        }

        if (token.Equals("Shift", StringComparison.OrdinalIgnoreCase))
        {
            modifier = ModifierKeys.Shift;
            return true;
        }

        if (token.Equals("Win", StringComparison.OrdinalIgnoreCase) ||
            token.Equals("Windows", StringComparison.OrdinalIgnoreCase))
        {
            modifier = ModifierKeys.Windows;
            return true;
        }

        modifier = ModifierKeys.None;
        return false;
    }

    private static string FormatDisplayKey(Key key)
    {
        if (key >= Key.D0 && key <= Key.D9)
        {
            return ((char)('0' + (key - Key.D0))).ToString();
        }

        if (key >= Key.NumPad0 && key <= Key.NumPad9)
        {
            return "Num" + (key - Key.NumPad0);
        }

        return key switch
        {
            Key.Return => "Enter",
            Key.Escape => "Esc",
            Key.Back => "Backspace",
            Key.Capital => "CapsLock",
            Key.PageUp => "PgUp",
            Key.PageDown => "PgDn",
            Key.Left => "←",
            Key.Right => "→",
            Key.Up => "↑",
            Key.Down => "↓",
            Key.OemPlus => "+",
            Key.OemMinus => "-",
            Key.OemComma => ",",
            Key.OemPeriod => ".",
            Key.OemQuestion => "/",
            Key.OemSemicolon => ";",
            Key.OemQuotes => "'",
            Key.OemOpenBrackets => "[",
            Key.OemCloseBrackets => "]",
            Key.OemPipe => "\\",
            Key.OemTilde => "`",
            _ => key.ToString()
        };
    }
}

public static class ShortcutService
{
    internal const string SettingsKeyPath = @"Software\ColorPicker";
    internal const string DefaultValueName = "EyedropperShortcut";

    public static event EventHandler? Changed;

    public static ShortcutGesture Load() => Load(DefaultValueName);

    public static void Save(ShortcutGesture gesture) => Save(gesture, DefaultValueName);

    internal static ShortcutGesture Load(string valueName)
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(SettingsKeyPath, writable: false);
            var stored = key?.GetValue(valueName) as string;
            return ShortcutGesture.TryParse(stored, out var gesture)
                ? gesture
                : ShortcutGesture.Default;
        }
        catch
        {
            return ShortcutGesture.Default;
        }
    }

    internal static void Save(ShortcutGesture gesture, string valueName)
    {
        using var key = Registry.CurrentUser.CreateSubKey(SettingsKeyPath, writable: true)
            ?? throw new InvalidOperationException("无法打开颜色选取器设置注册表。");
        key.SetValue(valueName, gesture.StorageText, RegistryValueKind.String);

        if (valueName == DefaultValueName)
        {
            Changed?.Invoke(null, EventArgs.Empty);
        }
    }
}