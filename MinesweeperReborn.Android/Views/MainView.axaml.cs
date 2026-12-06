using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Styling;
using MinesweeperReborn;

namespace MinesweeperReborn.Android.Views;

public partial class MainView : UserControl
{
    public MainView()
    {
        InitializeComponent();
        MobileNavigation.StateChanged += UpdateNavigationBar;
        MobileNavigation.Initialize(ContentHost, new MinesweeperReborn.GameView(), CompactDialogHost);
    }

    private void UpdateNavigationBar()
    {
        NavigationBar.IsVisible = MobileNavigation.HasPreviousView;
        CompactDialogOverlay.IsVisible = MobileNavigation.CurrentView?.IsCompactDialog == true;
        var isDarkTheme = Avalonia.Application.Current?.ActualThemeVariant == ThemeVariant.Dark;
        var surfaceColor = isDarkTheme ? Color.Parse("#FF2B2B2B") : Color.Parse("#FFF5F5F5");
        NavigationBar.Background = new SolidColorBrush(surfaceColor);
        CompactDialogSurface.Background = new SolidColorBrush(surfaceColor);
        if (MobileNavigation.CurrentView is MobileView view)
        {
            PageTitle.Text = view.DisplayTitle;
            CompactDialogTitle.Text = view.DisplayTitle;
        }
    }

    private void Back_Click(object? sender, RoutedEventArgs e) => MobileNavigation.TryGoBack();

    private void CompactDialogBackdrop_PointerPressed(object? sender, PointerPressedEventArgs e) =>
        MobileNavigation.TryGoBack();
}