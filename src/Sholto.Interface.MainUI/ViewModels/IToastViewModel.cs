using System.ComponentModel;

namespace Sholto.Interface.MainUI.ViewModels;

/// <summary>The brief confirmation text on the main window. Some toasts can be clicked (a saved recording opens its
/// folder); they say what a click does in <see cref="ToastAction"/>.</summary>
public interface IToastViewModel : INotifyPropertyChanged
{
    /// <summary>Brief confirmation text (e.g. "Added to Warmup Set"); null = hidden.</summary>
    string? Toast { get; }

    bool HasToast { get; }

    /// <summary>What clicking the toast does (e.g. "Click to open the folder"); null when a click does nothing.</summary>
    string? ToastAction { get; }

    bool HasToastAction { get; }

    /// <summary>Show <paramref name="text"/>; it clears itself a moment later.</summary>
    void Show(string text);

    /// <summary>Show <paramref name="text"/> with a click that runs <paramref name="action"/>, described by
    /// <paramref name="actionText"/>; it stays up longer, then clears itself.</summary>
    void Show(string text, string actionText, Action action);

    /// <summary>The toast was clicked: it hides and runs its action, if it has one.</summary>
    void Click();
}
