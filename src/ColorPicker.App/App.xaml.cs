using System.Windows;
using ColorPicker.App.Models;
using ColorPicker.App.Services;

namespace ColorPicker.App;

public partial class App : Application
{

    protected override void OnStartup(StartupEventArgs e)
    {
        SettingsStore.Initialize();
        ThemeService.ApplyTheme(SettingsStore.Current.Theme, persist: false);
        base.OnStartup(e);
    }
}