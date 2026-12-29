using Sholto.Data.Loops;
using Sholto.Interface.Controller.Gestures;
using Sholto.Interface.Controller.Mappings;
using Sholto.Interface.Controller.Mappings.Ddj400;
using Sholto.Interface.Controller.Mappings.DdjFlx4;
using Sholto.Interface.Controller.Midi;

namespace Sholto.Interface.Controller.Tests;

/// <summary>Two supported controllers: each device gets its own mapping, neither mapping acts on what only the other
/// device sends, and with both plugged in only the DDJ-FLX4 is used.</summary>
public sealed class ControllerSelectionTests : IDisposable
{
    private const string Flx4Card = " 1 [DDJFLX4        ]: USB-Audio - DDJ-FLX4";
    private const string Ddj400Card = " 2 [DDJ400         ]: USB-Audio - DDJ-400";

    private readonly NamedMidiPortOpener _opener = new();
    private readonly FakeRawMidiPort _flx4 = new();
    private readonly FakeRawMidiPort _ddj400 = new();
    private readonly MappingRegistry _registry = new(new ControllerMappingCatalog(new ControllerMappingsOptions()).Mappings);
    private readonly MidiManager _manager;
    private readonly List<ControllerEvent> _events = [];

    public ControllerSelectionTests()
    {
        _manager = new MidiManager(_registry, _opener, new RecordingLogFactory());
        _manager.EventReceived += _events.Add;
    }

    public void Dispose() => _manager.Dispose();

    [Fact]
    public void Each_card_name_finds_its_own_mapping()
    {
        Assert.IsType<DdjFlx4Mapping>(_registry.FindForDevice(Flx4Card));
        Assert.IsType<Ddj400Mapping>(_registry.FindForDevice(Ddj400Card));
        Assert.Null(_registry.FindForDevice(" 0 [PCH            ]: HDA-Intel - HDA Intel PCH"));
        Assert.Equal(18, _registry.Mappings.Count);
    }

    [Fact]
    public void A_ddj400_alone_connects_with_its_mapping_and_is_sent_no_start_up_message()
    {
        _opener.PluggedIn[Ddj400Card] = _ddj400;

        Assert.True(_manager.Connect());

        Assert.IsType<Ddj400Mapping>(_manager.Mapping);
        Assert.Empty(_ddj400.Sent);
        _ddj400.Receive(0x90, 0x47, 0x7F);
        _ddj400.Receive(0x91, 0x4D, 0x7F);
        Assert.Equal([new ControllerEvent.ShiftPlayPressed(0), new ControllerEvent.Reloop(1, ExitsRunningLoop: true)], _events);
    }

    [Fact]
    public void With_both_plugged_in_only_the_flx4_is_opened()
    {
        _opener.PluggedIn[Ddj400Card] = _ddj400;
        _opener.PluggedIn[Flx4Card] = _flx4;

        Assert.True(_manager.Connect());

        Assert.IsType<DdjFlx4Mapping>(_manager.Mapping);
        Assert.Equal([Flx4Card], _opener.Opened);
        _ddj400.Receive(0x90, 0x0B, 0x7F);
        Assert.Empty(_events);
        _flx4.Receive(0x90, 0x0B, 0x7F);
        Assert.Equal([new ControllerEvent.PlayPressed(0)], _events);
    }

    [Theory]
    [InlineData(1, 0x47)]   // SHIFT + PLAY
    [InlineData(2, 0x47)]
    [InlineData(1, 0x14)]   // LOOP IN held
    [InlineData(2, 0x14)]
    [InlineData(1, 0x67)]   // platter touch with SHIFT
    [InlineData(2, 0x67)]
    [InlineData(5, 0x66)]   // BEAT ◀ ▶ with SHIFT
    [InlineData(5, 0x6B)]
    public void Notes_only_the_ddj400_sends_mean_nothing_to_the_flx4(int channel, int key)
    {
        var note = new NoteEvent(channel, key, 127, IsDown: true);

        Assert.Null(new DdjFlx4Mapping().Translate(note));
        Assert.NotNull(new Ddj400Mapping().Translate(note));
    }

    [Theory]
    [InlineData(1, 0x0E)]    // SHIFT + PLAY
    [InlineData(2, 0x0E)]
    [InlineData(11, 0x15)]   // the browse press of some firmwares
    public void Notes_only_the_flx4_sends_mean_nothing_to_the_ddj400(int channel, int key)
    {
        var note = new NoteEvent(channel, key, 127, IsDown: true);

        Assert.NotNull(new DdjFlx4Mapping().Translate(note));
        Assert.Null(new Ddj400Mapping().Translate(note));
    }

    [Fact]
    public void Controls_only_one_of_them_sends_mean_nothing_to_the_other()
    {
        var vinylOffPlatter = new CcEvent(1, 0x23, 65);
        Assert.Null(new DdjFlx4Mapping().Translate(vinylOffPlatter));
        Assert.NotNull(new Ddj400Mapping().Translate(vinylOffPlatter));

        var legacyBrowse = new CcEvent(11, 0x40, 65);
        Assert.NotNull(new DdjFlx4Mapping().Translate(legacyBrowse));
        Assert.Null(new Ddj400Mapping().Translate(legacyBrowse));
    }

    /// <summary>The same number is a different button: 4 BEAT / EXIT on the DDJ-FLX4, RELOOP / EXIT on the DDJ-400.</summary>
    [Fact]
    public void Reloop_exit_tells_the_app_to_end_a_running_loop_and_the_flx4s_reloop_does_not()
    {
        var sender = new RecordingCommandSender();
        var recognizer = new GestureRecognizer(phraseTransitions: false);
        var translator = new GestureCommandTranslator(sender, recognizer);
        void Press(IControllerMapping mapping, int key)
        {
            var gesture = recognizer.Recognize(mapping.Translate(new NoteEvent(1, key, 127, IsDown: true))!, DateTime.UnixEpoch);
            translator.Translate(gesture!.Value);
        }

        Press(new Ddj400Mapping(), 0x4D);
        Press(new Ddj400Mapping(), 0x50);
        Press(new DdjFlx4Mapping(), 0x50);

        Assert.Equal([true, false, false], sender.Sent.Cast<Reloop>().Select(r => r.ExitsRunningLoop));
    }
}
