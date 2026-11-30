
using Avalonia.Controls;
using Avalonia.Interactivity;
using MinesweeperReborn;

namespace MinesweeperReborn.Android.Views;

public partial class MainView : UserControl
{
    public MainView()
    {
        InitializeComponent();
        MobileNavigation.StateChanged += UpdateNavigationBar;
        MobileNavigation.Initialize(ContentHost, new MinesweeperReborn.MainWindow());
    }

    private void UpdateNavigationBar()
    {
        NavigationBar.IsVisible = MobileNavigation.HasPreviousView;
        if (MobileNavigation.CurrentView is MobileView view)
            PageTitle.Text = view.DisplayTitle;
    }

    private void Back_Click(object? sender, RoutedEventArgs e) => MobileNavigation.TryGoBack();
}