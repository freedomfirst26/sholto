using System.ComponentModel;
using System.Runtime.CompilerServices;
using Sholto.Data.Timing;

namespace Sholto.Interface.MainUI.ViewModels;

/// <summary>The brief confirmation text: set by <see cref="Show(string)"/>, cleared on the app thread a moment later.
/// Only the newest toast's wait clears it, so an earlier toast's wait never cuts a later one short.</summary>
public sealed class ToastViewModel(IAppThread appThread, IToastDelay delay) : IToastViewModel
{
    private readonly IAppThread _appThread = appThread;
    private readonly IToastDelay _delay = delay;
    private int _shown;
    private Action? _action;

    public event PropertyChangedEventHandler? PropertyChanged;

    private string? _toast;
    /// <summary>Brief confirmation text (e.g. "Added to Warmup Set"); null = hidden.</summary>
    public string? Toast
    {
        get => _toast;
        private set { _toast = value; Notify(); Notify(nameof(HasToast)); }
    }
    public bool HasToast => !string.IsNullOrEmpty(_toast);

    private string? _toastAction;
    public string? ToastAction
    {
        get => _toastAction;
        private set
        {
            if (_toastAction == value) return;
            _toastAction = value;
            Notify();
            Notify(nameof(HasToastAction));
        }
    }
    public bool HasToastAction => !string.IsNullOrEmpty(_toastAction);

    public void Show(string text) => Show(text, null, null, ToastLength.Brief);

    public void Show(string text, string actionText, Action action) => Show(text, actionText, action, ToastLength.Action);

    public void Click()
    {
        var action = _action;
        if (!HasToast) return;
        Hide();
        action?.Invoke();
    }

    private void Show(string text, string? actionText, Action? action, ToastLength length)
    {
        int shown = ++_shown;
        _action = action;
        ToastAction = actionText;
        Toast = text;
        _delay.After(length, () => _appThread.Post(() =>
        {
            if (shown == _shown) Hide();
        }));
    }

    private void Hide()
    {
        _action = null;
        ToastAction = null;
        Toast = null;
    }

    private void Notify([CallerMemberName] string? name = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}
