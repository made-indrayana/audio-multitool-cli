using Avalonia.Threading;

namespace AudioMultitool.App;

internal static class UiDispatcher
{
    /// <summary>Runs the action on the UI thread, inline when already there.</summary>
    public static void Post(Action action)
    {
        if (Dispatcher.UIThread.CheckAccess())
        {
            action();
        }
        else
        {
            Dispatcher.UIThread.Post(action);
        }
    }
}
