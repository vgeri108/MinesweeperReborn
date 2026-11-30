using Android.App;
using Android.Content.PM;
using Android.OS;
using Avalonia;
using Avalonia.Android;
using MinesweeperReborn;
using System;
using System.Threading.Tasks;

namespace MinesweeperReborn.Android;

[Activity(
    Label = "MinesweeperReborn.Android",
    Theme = "@style/MyTheme.NoActionBar",
    Icon = "@drawable/icon",
    MainLauncher = true,
    ConfigurationChanges = ConfigChanges.Orientation | ConfigChanges.ScreenSize | ConfigChanges.UiMode)]
public class MainActivity : AvaloniaMainActivity
{
    private static MainActivity? instance;

    protected override void OnCreate(Bundle? savedInstanceState)
    {
        instance = this;
        base.OnCreate(savedInstanceState);
    }

    public override void OnBackPressed()
    {
        if (MobileNavigation.TryGoBack())
            return;

        if (OperatingSystem.IsAndroidVersionAtLeast(24) &&
            !OperatingSystem.IsAndroidVersionAtLeast(33))
            base.OnBackPressed();
        else
            Finish();
    }

    internal static void ExitApplication() => instance?.Finish();

    internal static Task LaunchUriAsync(Uri uri)
    {
        if (instance is null)
            throw new InvalidOperationException("The Android activity is not available.");

        instance.StartActivity(new global::Android.Content.Intent(
            global::Android.Content.Intent.ActionView,
            global::Android.Net.Uri.Parse(uri.AbsoluteUri)));
        return Task.CompletedTask;
    }
}
