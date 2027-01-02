using System.Windows;
using ColorPicker.App.Models;
using ColorPicker.App.Services;

namespace ColorPicker.App;

public partial class App : Application
{
    private SingleInstanceService? _singleInstance;
    private MainWindow? _mainWindow;

    protected override void OnStartup(StartupEventArgs e)
    {
        _singleInstance = SingleInstanceService.TryAcquire(RequestShowMainWindow);
        if (_singleInstance is null)
        {
            Shutdown();
            return;
        }

        SettingsStore.Initialize();
        StartupService.UpgradeLegacyRegistration();
        LanguageService.Initialize(SettingsStore.Current.Language);
        ThemeService.PrimeAccent(SettingsStore.Current.AccentColor);
        ThemeService.ApplyTheme(SettingsStore.Current.Theme, persist: false);
        base.OnStartup(e);

        _mainWindow = new MainWindow();
        MainWindow = _mainWindow;
        if (StartupService.ShouldStartHidden(e.Args, SettingsStore.Current.SilentStartup))
        {
            _mainWindow.StartHiddenToTray();
        }
        else
        {
            _mainWindow.Show();
        }
    }

    private void RequestShowMainWindow()
    {
        if (Dispatcher.HasShutdownStarted)
        {
            return;
        }

        Dispatcher.BeginInvoke(new Action(() => _mainWindow?.ShowFromExternalRequest()));
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _singleInstance?.Dispose();
        _singleInstance = null;
        base.OnExit(e);
    }
}
