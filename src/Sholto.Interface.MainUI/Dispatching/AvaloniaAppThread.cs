using Avalonia.Threading;
using Sholto.Data.Timing;

namespace Sholto.Interface.MainUI.Dispatching;

/// <summary>The app thread is Avalonia's UI thread.</summary>
public sealed class AvaloniaAppThread : IAppThread
{
    public void Post(Action action) => Dispatcher.UIThread.Post(action);

    public bool IsCurrent => Dispatcher.UIThread.CheckAccess();
}
