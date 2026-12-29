using System.ComponentModel;
using System.Runtime.CompilerServices;
using Sholto.Data.Loading;
using Sholto.Data.Messaging;
using Sholto.Data.Surface;

namespace Sholto.Interface.MainUI.ViewModels.Glance;

/// <summary>Projects the App's load-guard state into the replace-a-playing-deck warning, and sends the undo
/// command.</summary>
public sealed class LoadFeedbackViewModel :
    IEventHandler<LoadConfirmPending>, INotifyPropertyChanged
{
    private readonly ICommandSender _sender;

    public LoadFeedbackViewModel(ICommandSender sender, IEventSubscriber subscriber)
    {
        _sender = sender;
        subscriber.Subscribe<LoadConfirmPending>(this);
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    private string _warningText = "";
    public string WarningText
    {
        get => _warningText;
        private set { if (_warningText == value) return; _warningText = value; Notify(); Notify(nameof(HasWarning)); }
    }

    public bool HasWarning => _warningText.Length > 0;

    /// <summary>The deck about to be replaced; -1 while nothing is pending.</summary>
    public int WarningDeck { get; private set; } = -1;

    public void Undo() =>
        _sender.Send(new UndoLastLoad(new Origin(InterfaceIds.MainUI, "load-toast", "load.undo")));

    public void Handle(in LoadConfirmPending e)
    {
        // The deck first: the text's own change is what tells the views to look at both.
        WarningDeck = e.Pending ? e.Deck : -1;
        WarningText = e.Pending
            ? $"Deck {e.Deck + 1} is playing. Press again to replace it."
            : "";
    }

    private void Notify([CallerMemberName] string? name = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}
