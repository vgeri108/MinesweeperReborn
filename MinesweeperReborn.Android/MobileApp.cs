using Avalonia;
using Avalonia.Styling;

namespace MinesweeperReborn;

internal static class App
{
    public static void ApplyThemePreference()
    {
        Avalonia.Application.Current!.RequestedThemeVariant = AppSettings.ThemePreference switch
        {
            AppThemePreference.Light => ThemeVariant.Light,
            AppThemePreference.Dark => ThemeVariant.Dark,
            _ => ThemeVariant.Default
        };
    }
}
