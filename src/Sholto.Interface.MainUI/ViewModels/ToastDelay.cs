using Microsoft.Extensions.Options;
using Sholto.Interface.MainUI.Configuration;

namespace Sholto.Interface.MainUI.ViewModels;

/// <summary>The real wait, as long as <see cref="ToastOptions"/> says for each <see cref="ToastLength"/>.</summary>
public sealed class ToastDelay(IOptions<ToastOptions> options) : IToastDelay
{
    private readonly TimeSpan _brief = TimeSpan.FromMilliseconds(options.Value.BriefMilliseconds);
    private readonly TimeSpan _action = TimeSpan.FromMilliseconds(options.Value.ActionMilliseconds);

    public void After(ToastLength length, Action elapsed) =>
        Task.Delay(length == ToastLength.Action ? _action : _brief).ContinueWith(_ => elapsed(), TaskScheduler.Default);
}
