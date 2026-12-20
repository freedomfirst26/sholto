using Sholto.Interface.MainUI.ViewModels;
using Sholto.TestSupport;

namespace Sholto.Interface.MainUI.Tests;

/// <summary>The toast hides itself a moment after it is shown, and the clear comes back through the app
/// thread rather than being set from the thread the wait ran on. A toast with an action stays up longer and runs it
/// once when clicked; only the newest toast's wait clears it.</summary>
public class ToastViewModelTests
{
    private readonly QueuedAppThread _thread = new();
    private readonly HandDelay _delay = new();
    private readonly ToastViewModel _toast;

    public ToastViewModelTests() => _toast = new ToastViewModel(_thread, _delay);

    [Fact]
    public void A_toast_clears_only_through_the_app_thread()
    {
        _toast.Show("Hi");

        Assert.Equal("Hi", _toast.Toast);
        Assert.True(_toast.HasToast);
        Assert.False(_toast.HasToastAction);
        Assert.Equal(ToastLength.Brief, _delay.Lengths[^1]);
        Assert.Equal(0, _thread.Pending);

        _delay.Elapse(0);

        Assert.Equal(1, _thread.Pending);
        Assert.Equal("Hi", _toast.Toast);

        _thread.Drain();

        Assert.Null(_toast.Toast);
        Assert.False(_toast.HasToast);
    }

    [Fact]
    public void A_toast_with_an_action_stays_longer_and_runs_it_once_when_clicked()
    {
        int runs = 0;
        _toast.Show("Mix saved", "Click to open the folder", () => runs++);

        Assert.Equal(ToastLength.Action, _delay.Lengths[^1]);
        Assert.Equal("Click to open the folder", _toast.ToastAction);

        _toast.Click();
        _toast.Click();

        Assert.Equal(1, runs);
        Assert.False(_toast.HasToast);
        Assert.False(_toast.HasToastAction);
    }

    [Fact]
    public void An_earlier_toasts_wait_does_not_clear_a_later_toast()
    {
        _toast.Show("First");
        _toast.Show("Second");

        _delay.Elapse(0);
        _thread.Drain();

        Assert.Equal("Second", _toast.Toast);

        _delay.Elapse(1);
        _thread.Drain();

        Assert.Null(_toast.Toast);
    }

    /// <summary>Waits that end when the test says so: Elapse runs the stored action synchronously.</summary>
    private sealed class HandDelay : IToastDelay
    {
        private readonly List<Action> _elapsed = [];

        public List<ToastLength> Lengths { get; } = [];

        public void After(ToastLength length, Action elapsed)
        {
            Lengths.Add(length);
            _elapsed.Add(elapsed);
        }

        public void Elapse(int index) => _elapsed[index]();
    }
}
