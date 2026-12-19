using Sholto.Interface.Controller.Mappings.DdjFlx4;

namespace Sholto.Interface.Controller.Tests;

/// <summary>The DDJ-FLX4 remaps Shift + PLAY to its own note, 0x47 on the deck's channel (Mixxx's value, like
/// Shift + CUE's 0x48); only its press means anything.</summary>
public class DdjFlx4MappingShiftPlayTests
{
    private readonly DdjFlx4Mapping _mapping = new();

    private ControllerEvent? Note(int channel, int key, bool down) =>
        _mapping.Translate(new NoteEvent(channel, key, down ? 127 : 0, IsDown: down));

    [Fact]
    public void Shift_play_note_is_a_queue_press()
    {
        // Wire channels 1 and 2 (status 0x90 / 0x91) are Deck 1 and Deck 2.
        Assert.Equal(new ControllerEvent.ShiftPlayPressed(0), Note(1, 0x47, down: true));
        Assert.Equal(new ControllerEvent.ShiftPlayPressed(1), Note(2, 0x47, down: true));
        Assert.Null(Note(1, 0x47, down: false));
        Assert.Null(Note(2, 0x47, down: false));
    }

    [Fact]
    public void Plain_play_note_is_still_a_play_press()
    {
        Assert.Equal(new ControllerEvent.PlayPressed(0), Note(1, 0x0B, down: true));
        Assert.Equal(new ControllerEvent.PlayPressed(1), Note(2, 0x0B, down: true));
    }
}
