using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using MinesweeperReborn;
using MinesweeperReborn.Android.ViewModels;
using MinesweeperReborn.Android.Views;
using MinesweeperReborn.Localization;

namespace MinesweeperReborn.Android;

public partial class App : Avalonia.Application
{
    public override void Initialize()
    {
        JsonManager.Load();
        MobileAssetInstaller.CopyBundledAssets();
        ThemeManager.LoadTheme(AppSettings.CurrentTheme);
        LanguageSettings.ApplyAtStartup();
        AvaloniaXamlLoader.Load(this);
        MinesweeperReborn.App.ApplyThemePreference();
#if DEBUG
        this.AttachDeveloperTools();
#endif
    }

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            desktop.MainWindow = new MinesweeperReborn.Android.Views.MainWindow
            {
                DataContext = new MainViewModel()
            };
        }
        else if (ApplicationLifetime is IActivityApplicationLifetime singleViewFactoryApplicationLifetime)
        {
            singleViewFactoryApplicationLifetime.MainViewFactory = () => new MainView { DataContext = new MainViewModel() };
        }
        else if (ApplicationLifetime is ISingleViewApplicationLifetime singleViewPlatform)
        {
            singleViewPlatform.MainView = new MainView
            {
                DataContext = new MainViewModel()
            };
        }

        base.OnFrameworkInitializationCompleted();
    }
}