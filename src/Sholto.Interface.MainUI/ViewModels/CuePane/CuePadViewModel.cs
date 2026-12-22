using System.ComponentModel;
using System.Globalization;
using System.Runtime.CompilerServices;
using Sholto.Data.Cues;
using Sholto.Data.Messaging;
using Sholto.Data.Mixer;
using Sholto.Data.Surface;

namespace Sholto.Interface.MainUI.ViewModels.CuePane;

/// <summary>One of a deck's eight hot-cue pads in the cue pane: what the App saved on it, and its edit popover.
/// Clicking an empty pad sets a cue at the playhead; clicking a filled one opens the popover (name, colour; edits apply as they happen); the pad's own X deletes it.
/// Every change is a command; the pad changes when the App answers with a new list.</summary>
public sealed class CuePadViewModel(int deck, int index, ICommandSender sender) : INotifyPropertyChanged
{
    private readonly int _deck = deck;
    private readonly ICommandSender _sender = sender;

    private HotCue? _cue;
    private bool _canSet;
    private bool _isEditing;
    private bool _opening;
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

    /// <summary>How the pad triggers (the App's answer; Play until it says otherwise).</summary>
    public HotCueTriggerMode Mode => _cue?.Mode ?? HotCueTriggerMode.Play;
    public bool IsPlayMode => Mode == HotCueTriggerMode.Play;
    public bool IsHoldMode => Mode == HotCueTriggerMode.Hold;
    public string ModeTip => IsPlayMode ? "Play mode: tap to jump and keep playing (click for Hold)" : "Hold mode: plays only while held (click for Play)";

    /// <summary>The mode icon clicked: ask the App to switch between Play and Hold.</summary>
    public void ToggleMode()
    {
        if (_cue is null) return;
        var next = IsPlayMode ? HotCueTriggerMode.Hold : HotCueTriggerMode.Play;
        _sender.Send(new SetHotCueMode(_deck, index, next, Ui("mode")));
    }
    public string Name => _cue?.Name ?? "";
    public bool HasName => !string.IsNullOrEmpty(_cue?.Name);
    public string TimeText => _cue is { } c ? MinutesSeconds(c.PositionSec) : "";

    public bool IsEditing => _isEditing;

    public string EditName
    {
        get => _editName;
        set
        {
            if (_editName == (value ?? "")) return;
            _editName = value ?? "";
            Notify(nameof(EditName)); Notify(nameof(HasEditName));
            Apply();
        }
    }

    /// <summary>The name box has text (the clear X shows).</summary>
    public bool HasEditName => _editName.Length > 0;

    /// <summary>The clear X: empty the name box (and so the cue's name).</summary>
    public void ClearName() => EditName = "";

    public CueColour EditColour => _editColour;

    /// <summary>The App's cue on this pad, or null.</summary>
    public void SetCue(HotCue? cue)
    {
        _cue = cue;
        Notify(nameof(IsSet)); Notify(nameof(IsEmpty)); Notify(nameof(Colour));
        Notify(nameof(Name)); Notify(nameof(HasName));
        Notify(nameof(Mode)); Notify(nameof(IsPlayMode)); Notify(nameof(IsHoldMode)); Notify(nameof(ModeTip)); Notify(nameof(TimeText));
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
        _opening = true;
        EditName = cue.Name ?? "";
        PickColour(cue.Colour);
        _opening = false;
        Set(ref _isEditing, true, nameof(IsEditing));
        EditingChanged?.Invoke(true);
    }

    public void PickColour(CueColour colour)
    {
        if (_editColour == colour) return;
        _editColour = colour;
        Notify(nameof(EditColour));
        Apply();
    }

    /// <summary>Edits apply as they happen: each change to the name or colour is sent to the App.</summary>
    private void Apply()
    {
        if (_opening || _cue is null) return;
        if (_cue.Value.Colour == _editColour && (_cue.Value.Name ?? "") == _editName) return;
        _sender.Send(new UpdateHotCue(_deck, index, _editColour, _editName, Ui("edit")));
    }

    /// <summary>Enter: the edits are already applied; close.</summary>
    public void Save() => Close();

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

    /// <summary>A position in track seconds as the "m:ss" the pad shows.</summary>
    private string MinutesSeconds(double sec)
    {
        var t = TimeSpan.FromSeconds(Math.Max(0, sec));
        return string.Create(CultureInfo.InvariantCulture, $"{(int)t.TotalMinutes}:{t.Seconds:00}");
    }

    private void Set<T>(ref T field, T value, string name)
    {
        if (EqualityComparer<T>.Default.Equals(field, value)) return;
        field = value;
        Notify(name);
    }

    private void Notify([CallerMemberName] string? name = null) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}
