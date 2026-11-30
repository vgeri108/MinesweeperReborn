using Avalonia.Interactivity;
using MinesweeperReborn.Localization;
using System;
using System.Threading.Tasks;

namespace MinesweeperReborn.Views;

public partial class AppSettingsMenu : MobileView
{
    public bool RestartRequested { get; private set; }

    public override string DisplayTitle => Strings.ApplicationSettings;

    public AppSettingsMenu()
    {
        InitializeComponent();
        UpdateCheck.IsChecked = AppSettings.AutomaticUpdateSearch;
        ContinueSaved.IsChecked = AppSettings.AlwaysContinueSavedGame;
        SaveExit.IsChecked = AppSettings.AlwaysSaveGameOnExit;
        LanguagePreferenceComboBox.SelectedIndex = (int)LanguageSettings.Preference;
        ThemePreferenceComboBox.SelectedIndex = (int)AppSettings.ThemePreference;
    }

    private async void OK_Click(object? sender, RoutedEventArgs e)
    {
        AppSettings.AutomaticUpdateSearch = UpdateCheck.IsChecked == true;
        AppSettings.AlwaysContinueSavedGame = ContinueSaved.IsChecked == true;
        AppSettings.AlwaysSaveGameOnExit = SaveExit.IsChecked == true;
        AppSettings.ThemePreference = (AppThemePreference)ThemePreferenceComboBox.SelectedIndex;
        App.ApplyThemePreference();

        LanguagePreference preference = (LanguagePreference)LanguagePreferenceComboBox.SelectedIndex;
        bool languageChanged = preference != LanguageSettings.Preference;
        if (languageChanged)
        {
            LanguageSettings.SetPreference(preference);
            RestartRequested = await MobileMessageView.ConfirmAsync(
                Strings.Language,
                Strings.RestartNowPrompt) == true;
        }

        JsonManager.Save();
        Close();
    }

    private void Cancel_Click(object? sender, RoutedEventArgs e) => Close();

    private async void CheckUpdates_Click(object? sender, RoutedEventArgs e) =>
        await MobileNavigation.LaunchUriAsync(new Uri("https://github.com/vgeri108/MinesweeperReborn/releases"));

    private async void InstallModPlatform_Click(object? sender, RoutedEventArgs e) =>
        await ShowModPlatformUnavailable();

    private async void InstallModBrowser_Click(object? sender, RoutedEventArgs e) =>
        await ShowModPlatformUnavailable();

    private async void InstallThemeBrowser_Click(object? sender, RoutedEventArgs e) =>
        await ShowModPlatformUnavailable();

    private async void OpenModFolder_Click(object? sender, RoutedEventArgs e) =>
        await ShowModPlatformUnavailable();

    private static Task ShowModPlatformUnavailable() =>
        MobileMessageView.ShowAsync(
            Strings.ApplicationSettings,
            "A PC-s modplatform Androidon nem használható.");
}
