using Avalonia;
using Avalonia.Controls;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace MinesweeperReborn;

public abstract class MobileView : UserControl
{
    public virtual string DisplayTitle => GetType().Name;
    public virtual bool IsCompactDialog => false;

    public virtual void Close(object? result = null)
    {
        MobileNavigation.Close(this, result);
    }

    protected Task ShowViewAsync(MobileView view) => MobileNavigation.ShowDialogAsync(view);

}

public static class MobileNavigation
{
    private sealed record Entry(MobileView View, TaskCompletionSource<object?>? Completion);

    private static readonly List<Entry> Views = new();
    private static ContentControl? host;
    private static ContentControl? dialogHost;

    public static event Action? StateChanged;
    public static Func<bool>? BackRequested { get; set; }
    public static Action? ExitRequested { get; set; }
    public static bool HasPreviousView => Views.Count > 1 && !CurrentView!.IsCompactDialog;
    public static MobileView? CurrentView => Views.Count == 0 ? null : Views[Views.Count - 1].View;

    public static void Initialize(ContentControl contentHost, MobileView mainView, ContentControl compactDialogHost)
    {
        host = contentHost;
        dialogHost = compactDialogHost;
        Views.Clear();
        Views.Add(new Entry(mainView, null));
        UpdateHost();
    }

    public static async Task ShowDialogAsync(MobileView view)
    {
        await ShowDialogWithResultAsync(view);
    }

    public static async Task<T?> ShowDialogAsync<T>(MobileView view)
    {
        object? result = await ShowDialogWithResultAsync(view);
        return result is null ? default : (T)result;
    }

    private static Task<object?> ShowDialogWithResultAsync(MobileView view)
    {
        TaskCompletionSource<object?> completion = new(TaskCreationOptions.RunContinuationsAsynchronously);
        Push(view, completion);
        return completion.Task;
    }

    public static void Close(MobileView view, object? result = null)
    {
        if (Views.Count == 0 || !ReferenceEquals(Views[Views.Count - 1].View, view))
        {
            throw new InvalidOperationException("Only the active Android view can be closed.");
        }

        if (Views.Count == 1)
        {
            ExitRequested?.Invoke();
            return;
        }

        Entry entry = Views[Views.Count - 1];
        Views.RemoveAt(Views.Count - 1);
        UpdateHost();
        entry.Completion?.TrySetResult(result);
    }

    public static bool TryGoBack()
    {
        if (Views.Count > 1)
        {
            Close(Views[Views.Count - 1].View);
            return true;
        }

        return BackRequested?.Invoke() ?? false;
    }

    public static Task LaunchUriAsync(Uri uri) => MinesweeperReborn.Android.MainActivity.LaunchUriAsync(uri);

    private static void Push(MobileView view, TaskCompletionSource<object?> completion)
    {
        if (host is null)
        {
            throw new InvalidOperationException("Android navigation has not been initialized.");
        }

        Views.Add(new Entry(view, completion));
        UpdateHost();
    }

    private static void UpdateHost()
    {
        MobileView? currentView = CurrentView;
        MobileView? screenView = null;
        foreach (Entry entry in Views)
        {
            if (!entry.View.IsCompactDialog)
                screenView = entry.View;
        }

        host!.Content = screenView;
        dialogHost!.Content = currentView?.IsCompactDialog == true ? currentView : null;
        StateChanged?.Invoke();
    }
}
