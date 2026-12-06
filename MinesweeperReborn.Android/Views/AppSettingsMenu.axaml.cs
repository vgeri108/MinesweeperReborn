using Avalonia.Controls.Primitives;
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

        MineVibrationSlider.Value = AppSettings.MineVibration;
        ActionVibrationSlider.Value = AppSettings.ActionVibration;
        LongPressSlider.Value = AppSettings.LongPressDuration;
        MineVibrationValue.Text = $"{(int)MineVibrationSlider.Value} ms";
        ActionVibrationValue.Text = $"{(int)ActionVibrationSlider.Value} ms";
        LongPressValue.Text = $"{(int)LongPressSlider.Value} ms";
    }

    private async void OK_Click(object? sender, RoutedEventArgs e)
    {
        AppSettings.AutomaticUpdateSearch = UpdateCheck.IsChecked == true;
        AppSettings.AlwaysContinueSavedGame = ContinueSaved.IsChecked == true;
        AppSettings.AlwaysSaveGameOnExit = SaveExit.IsChecked == true;
        AppSettings.MineVibration = (int)MineVibrationSlider.Value;
        AppSettings.ActionVibration = (int)ActionVibrationSlider.Value;
        AppSettings.LongPressDuration = (int)LongPressSlider.Value;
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

    private void MineVibrationSlider_ValueChanged(object? sender, RangeBaseValueChangedEventArgs e)
    {
        MineVibrationValue.Text = $"{(int)e.NewValue} ms";
    }
    private void ActionVibrationSlider_ValueChanged(object? sender, RangeBaseValueChangedEventArgs e)
    {
        ActionVibrationValue.Text = $"{(int)e.NewValue} ms";
    }
    private void LongPressSlider_ValueChanged(object? sender, RangeBaseValueChangedEventArgs e)
    {
        LongPressValue.Text = $"{(int)e.NewValue} ms";
    }
}
