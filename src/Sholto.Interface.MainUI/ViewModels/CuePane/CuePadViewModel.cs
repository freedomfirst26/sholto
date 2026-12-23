using System.Globalization;
using Sholto.Data.Cues;
using Sholto.Data.Messaging;
using Sholto.Data.Mixer;
using Sholto.Data.Surface;

namespace Sholto.Interface.MainUI.ViewModels.CuePane;

/// <summary>One of a deck's eight hot-cue pads in the cue pane: what the App saved on it, and its edit popover.
/// Clicking an empty pad sets a cue at the playhead; clicking a filled one opens the popover (name, colour; edits apply as they happen); the pad's own X deletes it.
/// Every change is a command; the pad changes when the App answers with a new list.</summary>
public sealed class CuePadViewModel(int deck, int index, ICommandSender sender, IBarBeatFormatter positions) : CueEditViewModel
{
    private readonly int _deck = deck;
    private readonly ICommandSender _sender = sender;
    private readonly IBarBeatFormatter _positions = positions;

    private HotCue? _cue;
    private bool _canSet;

    public override int MaxNameLength => 32;

    public int Index => index;

    /// <summary>1-8, as printed on the controller.</summary>
    public int Number => index + 1;

    public string Position => "";

    public void Jump() { }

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

    /// <summary>The App's cue on this pad, or null.</summary>
    public void SetCue(HotCue? cue)
    {
        _cue = cue;
        Notify(nameof(IsSet)); Notify(nameof(IsEmpty)); Notify(nameof(Colour));
        Notify(nameof(Name)); Notify(nameof(HasName));
        Notify(nameof(Mode)); Notify(nameof(IsPlayMode)); Notify(nameof(IsHoldMode)); Notify(nameof(ModeTip)); Notify(nameof(TimeText));
        if (cue is null) Close();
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
        Open(cue.Name, cue.Colour);
    }

    protected override void Apply(CueColour colour, string name)
    {
        if (_cue is not { } cue || (cue.Colour == colour && (cue.Name ?? "") == name)) return;
        _sender.Send(new UpdateHotCue(_deck, index, colour, name, Ui("edit")));
    }

    public void Delete()
    {
        if (_cue is not null) _sender.Send(new DeleteHotCue(_deck, index, Ui("delete")));
        Close();
    }

    private Origin Ui(string gesture) => new(InterfaceIds.MainUI, $"deck{_deck + 1}.cuepane.pad{Number}", gesture, _deck);

    /// <summary>A position in track seconds as the "m:ss" the pad shows.</summary>
    private string MinutesSeconds(double sec)
    {
        var t = TimeSpan.FromSeconds(Math.Max(0, sec));
        return string.Create(CultureInfo.InvariantCulture, $"{(int)t.TotalMinutes}:{t.Seconds:00}");
    }
}
