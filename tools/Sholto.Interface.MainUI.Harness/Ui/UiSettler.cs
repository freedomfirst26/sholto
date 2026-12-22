using Avalonia.Threading;
using Sholto.Data.Timing;

namespace Sholto.Interface.MainUI.Harness.Ui;

public sealed class UiSettler(ManualFrameClock gestureClock, ManualFrameClock uiClock) : IUiSettler
{
    private const int DefaultSettleMs = 400;

    private readonly ManualFrameClock _gestureClock = gestureClock;
    private readonly ManualFrameClock _uiClock = uiClock;

    public void Settle() => Settle(DefaultSettleMs);

    /// <summary>Lets posted work land: pumps the dispatcher and ticks the performance clock for
    /// <paramref name="ms"/> milliseconds.</summary>
    public void Settle(int ms)
    {
        var until = DateTime.UtcNow.AddMilliseconds(ms);
        while (DateTime.UtcNow < until)
        {
            _gestureClock.Tick();
            _uiClock.Tick();
            Dispatcher.UIThread.RunJobs();
            Thread.Sleep(10);
        }
    }
}
