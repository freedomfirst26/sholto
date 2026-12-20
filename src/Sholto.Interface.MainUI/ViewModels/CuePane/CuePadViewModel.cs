using System.ComponentModel;
using System.Runtime.CompilerServices;
using Sholto.Data;

namespace Sholto.Interface.MainUI.ViewModels.CuePane;

/// <summary>One of a deck's eight hot-cue pads in the cue pane: what the App saved on it, and its edit popover.
/// Clicking an empty pad sets a cue at the playhead; clicking a filled one opens the popover (name, colour, delete).
/// Every change is a command; the pad changes when the App answers with a new list.</summary>
public sealed class CuePadViewModel(int deck, int index, ICommandSender sender, CueTimeText time) : INotifyPropertyChanged
{
    private readonly int _deck = deck;
    private readonly ICommandSender _sender = sender;
    private readonly CueTimeText _time = time;

    private HotCue? _cue;
    private bool _canSet;
    private bool _isEditing;
    private string _editName = "";
    private CueColour _editColour;

    public event PropertyChangedEventHandler? PropertyChanged;

    /// <summary>The pad's popover opened or closed (the view shows or hides it).</summary>
    public event Action<bool>? EditingChanged;

    public int Index => index;

    /// <summary>1-8, as printed on the controller.</summary>
    public int Number => index + 1;

    public bool IsSet => _cue is not null;
    public bool IsEmpty => _cue is null;
    public CueColour Colour => _cue?.Colour ?? CueColour.Green;
    public string Name => _cue?.Name ?? "";
    public bool HasName => !string.IsNullOrEmpty(_cue?.Name);
    public string TimeText => _cue is { } c ? _time.Of(c.PositionSec) : "";

    public bool IsEditing => _isEditing;

    public string EditName
    {
        get => _editName;
        set => Set(ref _editName, value ?? "", nameof(EditName));
    }

    public CueColour EditColour => _editColour;

    /// <summary>The App's cue on this pad, or null.</summary>
    public void SetCue(HotCue? cue)
    {
        _cue = cue;
        Notify(nameof(IsSet)); Notify(nameof(IsEmpty)); Notify(nameof(Colour));
        Notify(nameof(Name)); Notify(nameof(HasName)); Notify(nameof(TimeText));
        if (cue is null && _isEditing) Close();
    }

    /// <summary>Whether an empty pad may be set (a track is loaded).</summary>
    public void SetCanSet(bool canSet) => _canSet = canSet;

    /// <summary>A click: set an empty pad at the playhead, or open the edit popover of a filled one.</summary>
    public void Click()
    {
        if (_cue is not { } cue)
        {
            if (_canSet) _sender.Send(new SetHotCueAtPlayhead(_deck, index, Ui("set")));
            return;
        }
        EditName = cue.Name ?? "";
        PickColour(cue.Colour);
        Set(ref _isEditing, true, nameof(IsEditing));
        EditingChanged?.Invoke(true);
    }

    public void PickColour(CueColour colour)
    {
        if (_editColour == colour) return;
        _editColour = colour;
        Notify(nameof(EditColour));
    }

    /// <summary>Enter: keep the typed name and the picked colour.</summary>
    public void Save()
    {
        if (_cue is not null) _sender.Send(new UpdateHotCue(_deck, index, _editColour, _editName, Ui("edit")));
        Close();
    }

    public void Delete()
    {
        if (_cue is not null) _sender.Send(new DeleteHotCue(_deck, index, Ui("delete")));
        Close();
    }

    /// <summary>Esc, or after save and delete.</summary>
    public void Close()
    {
        if (!_isEditing) return;
        Set(ref _isEditing, false, nameof(IsEditing));
        EditingChanged?.Invoke(false);
    }

    private Origin Ui(string gesture) => new(InterfaceIds.MainUI, $"deck{_deck + 1}.cuepane.pad{Number}", gesture, _deck);

    private void Set<T>(ref T field, T value, string name)
    {
        if (EqualityComparer<T>.Default.Equals(field, value)) return;
        field = value;
        Notify(name);
    }

    private void Notify([CallerMemberName] string? name = null) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}
