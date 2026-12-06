using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using MinesweeperReborn.Localization;
using System.Threading.Tasks;

namespace MinesweeperReborn;

public sealed class MobileMessageView : MobileView
{
    public override string DisplayTitle { get; }

    public MobileMessageView(string title, string message, bool confirm)
    {
        DisplayTitle = title;
        var buttons = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Right,
            Spacing = 8
        };

        if (confirm)
        {
            var noButton = new Button { Content = Strings.No, MinWidth = 88 };
            noButton.Click += (_, _) => Close(false);
            buttons.Children.Add(noButton);
        }

        var yesButton = new Button { Content = confirm ? Strings.Yes : Strings.Ok, MinWidth = 88 };
        yesButton.Click += (_, _) => Close(confirm ? true : null);
        buttons.Children.Add(yesButton);

        Content = new Border
        {
            Padding = new Thickness(20),
            Child = new StackPanel
            {
                Spacing = 20,
                Children =
                {
                    new TextBlock { Text = message, TextWrapping = TextWrapping.Wrap },
                    buttons
                }
            }
        };
    }

    public static Task ShowAsync(string title, string message) =>
        MobileNavigation.ShowDialogAsync(new MobileMessageView(title, message, confirm: false));

    public static Task<bool?> ConfirmAsync(string title, string message) =>
        MobileNavigation.ShowDialogAsync<bool?>(new MobileMessageView(title, message, confirm: true));
}

public sealed class MobileTextPromptView : MobileView
{
    private readonly TextBox input;

    public override string DisplayTitle { get; }

    public MobileTextPromptView(string title, string initialValue)
    {
        DisplayTitle = title;
        input = new TextBox { Text = initialValue };
        var saveButton = new Button { Content = Strings.StatisticsSave, MinWidth = 88 };
        saveButton.Click += (_, _) => Close(input.Text);
        var cancelButton = new Button { Content = Strings.Cancel, MinWidth = 88 };
        cancelButton.Click += (_, _) => Close();

        Content = new Border
        {
            Padding = new Thickness(20),
            Child = new StackPanel
            {
                Spacing = 12,
                Children =
                {
                    input,
                    new StackPanel
                    {
                        Orientation = Orientation.Horizontal,
                        HorizontalAlignment = HorizontalAlignment.Right,
                        Spacing = 8,
                        Children = { cancelButton, saveButton }
                    }
                }
            }
        };
    }

    public static Task<string?> ShowAsync(string title, string initialValue) =>
        MobileNavigation.ShowDialogAsync<string?>(new MobileTextPromptView(title, initialValue));
}
