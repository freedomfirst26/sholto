using Sholto.Data.Surface;
using Sholto.Interface.Controller.Mappings.PioneerDdj;
using Sholto.Interface.Controller.Mappings.Shared;
using Sholto.Interface.Controller.Midi;
using Sholto.Interface.Controller.Model;

namespace Sholto.Interface.Controller.Tests.PioneerDdj;

/// <summary>Holds a device's mapping to its <see cref="ExpectedDevice"/>, over every channel, note and control there is:
/// each expected message on both decks does its job, and every other one, decks 3 and 4 included, does nothing. No test
/// here says that a real unit sends these: nobody has checked one.</summary>
public abstract class PioneerDdjDeviceTests
{
    private const int MixerChannel = 7;
    private readonly PioneerDdjOptions _options;
    private readonly ExpectedDevice _expected;
    private readonly PioneerDdjMapping _mapping;
    private readonly PadJobs _padJobs = new(new PadJobOptions());

    protected PioneerDdjDeviceTests(PioneerDdjOptions options, ExpectedDevice expected)
    {
        _options = options;
        _expected = expected;
        _mapping = new PioneerDdjMapping(options);
    }

    [Fact]
    public void It_is_experimental_and_known_by_its_model_name_and_its_sound_card_is_not_recognised()
    {
        Assert.Equal(_expected.Name, _mapping.DeviceNameMatch);
        Assert.Empty(_mapping.AudioDeviceNameMatches);
        Assert.True(_mapping.IsExperimental);
    }

    [Fact]
    public void The_shared_defaults_are_what_they_were()
    {
        Assert.Equal((1, 2, 7, 64, 4), (_options.Deck0Channel, _options.Deck1Channel, _options.MixerChannel, _options.JogCenter, _options.FourBeatLoopBars));
        Assert.Equal(0x90, _options.NoteOnStatusBase);
        Assert.Equal<byte>(0x7F, _options.LightOnVelocity);
        Assert.Equal<byte>(0x00, _options.LightOffVelocity);
        Assert.Equal(_expected.PadOn, _options.PadLightOnVelocity);
        Assert.Equivalent(new PadJobOptions(), _options.PadJobs, strict: true);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Every_note_does_its_job_and_no_other_does_anything(bool isDown)
    {
        var expected = Notes(isDown);
        for (var channel = 1; channel <= 16; channel++)
            for (var note = 0; note < 128; note++)
            {
                var actual = _mapping.Translate(new NoteEvent(channel, note, isDown ? 127 : 0, isDown));
                Assert.True(Equals(expected.GetValueOrDefault((channel, note)), actual), $"channel {channel} note 0x{note:X2}: {actual}");
            }
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(63)]
    [InlineData(64)]
    [InlineData(65)]
    [InlineData(127)]
    public void Every_control_does_its_job_from_its_high_byte_and_no_other_does_anything(int value)
    {
        var expected = Controls(value);
        for (var channel = 1; channel <= 16; channel++)
            for (var control = 0; control < 128; control++)
            {
                var actual = _mapping.Translate(new CcEvent(channel, control, value));
                Assert.True(Equals(expected.GetValueOrDefault((channel, control)), actual), $"channel {channel} control 0x{control:X2}: {actual}");
            }
    }

    [Fact]
    public void Its_buttons_light_with_their_own_note()
    {
        for (var deck = 0; deck < 2; deck++)
        {
            Assert.Equal(Lit(deck, 0x0B), Light(deck, LightFunction.Play));
            Assert.Equal(Lit(deck, 0x0C), Light(deck, LightFunction.TransportCue));
            Assert.Equal(Lit(deck, _expected.HeadphoneCueLights ? 0x54 : null), Light(deck, LightFunction.Cue));
            Assert.Equal(Lit(deck, _expected.Sync), Light(deck, LightFunction.BeatSync));
            Assert.Equal(Lit(deck, _expected.LoopInLight), Light(deck, LightFunction.LoopIn));
            Assert.Equal(Lit(deck, _expected.LoopOutLight), Light(deck, LightFunction.LoopOut));
            byte[]? loaded = _expected.LoadedStatus is { } status ? [(byte)status, (byte)deck, 0x7F] : null;
            Assert.Equal(loaded, Light(deck, LightFunction.TrackLoaded));
        }
        byte[]? masterCue = _expected is { MasterCueLights: true, MasterCue: { } cue } ? [0x96, (byte)cue, 0x7F] : null;
        Assert.Equal(masterCue, Light(0, LightFunction.MasterCue));
        Assert.Equal([0x91, 0x0B, 0x00], _mapping.RenderLight(new ControllerLight(1, LightFunction.Play), false));
    }

    [Fact]
    public void Its_pads_and_pad_buttons_light_on_the_page_they_belong_to()
    {
        foreach (var page in Enum.GetValues<PadPage>())
            for (var deck = 0; deck < 2; deck++)
            {
                int? button = _expected.PadButtonsLight && _expected.PadButtons.TryGetValue(page, out var note) ? note : null;
                Assert.Equal(Lit(deck, button), _mapping.RenderLight(new ControllerLight(deck, LightFunction.PadMode, (int)page), true));
                for (var pad = 0; pad < 8; pad++)
                {
                    Assert.Equal(PadBytes(deck, page, pad, _expected.PadOn, 0x7F), _mapping.RenderPadLight(deck, page, pad, PadLight.On));
                    Assert.Equal(PadBytes(deck, page, pad, 0x00, 0x00), _mapping.RenderPadLight(deck, page, pad, PadLight.Off));
                }
            }
    }

    [Fact]
    public void Decks_3_and_4_the_meter_a_start_up_message_and_a_forced_pad_page_are_sent_nothing()
    {
        IControllerMapping mapping = _mapping;

        Assert.Null(mapping.RenderLight(new ControllerLight(2, LightFunction.Play), true));
        Assert.Null(mapping.RenderPadLight(3, PadPage.HotCue, 0, PadLight.On));
        Assert.Null(mapping.RenderPadLight(0, PadPage.HotCue, 8, PadLight.On));
        Assert.Null(mapping.RenderLevelMeter(0, 1.0));
        Assert.Null(mapping.StartupInit());
        Assert.Null(mapping.RenderPadMode(0, PadPage.HotCue));
    }

    // ---- what is expected -----------------------------------------------------------------

    private Dictionary<(int Channel, int Note), ControllerEvent> Notes(bool isDown)
    {
        var notes = new Dictionary<(int, int), ControllerEvent>();
        for (var deck = 0; deck < 2; deck++)
        {
            var channel = deck + 1;
            foreach (var (note, evt) in isDown ? DeckPresses(deck) : DeckReleases(deck)) notes.Add((channel, note), evt);
            foreach (var (page, first) in _expected.Pads)
                for (var pad = 0; pad < 8; pad++)
                {
                    if (_padJobs.Translate(deck, page, pad, shifted: false, isDown) is { } plain)
                        notes.Add((_expected.PadChannels[deck], first + pad), plain);
                    if (isDown && page == PadPage.HotCue && !_expected.ShiftDeletesHotCues) continue;
                    if (_padJobs.Translate(deck, page, pad, shifted: true, isDown) is not { } shifted) continue;
                    notes.Add(_expected.PadShiftChannels.Length > 0
                        ? (_expected.PadShiftChannels[deck], first + pad)
                        : (_expected.PadChannels[deck], first + pad + _expected.PadShiftOffset), shifted);
                }
        }

        if (_expected.BrowsePress is { } browse)
            notes.Add((MixerChannel, browse), isDown ? new ControllerEvent.BrowsePressed() : new ControllerEvent.BrowseReleased());
        if (!isDown) return notes;

        if (_expected.MasterCue is { } cue) notes.Add((MixerChannel, cue), new ControllerEvent.MasterCuePressed());
        if (_expected.HasBrowseLoadAndTrim)
        {
            notes.Add((MixerChannel, 0x46), new ControllerEvent.LoadToDeck(0));
            notes.Add((MixerChannel, 0x47), new ControllerEvent.LoadToDeck(1));
        }
        foreach (var channel in _expected.BeatArrowChannels)
        {
            notes.Add((channel, _expected.BeatLeft), new ControllerEvent.NudgeGrid(-1, -1));
            notes.Add((channel, 0x66), new ControllerEvent.NudgeGrid(-1, -1));
            notes.Add((channel, _expected.BeatRight), new ControllerEvent.NudgeGrid(-1, 1));
            notes.Add((channel, 0x6B), new ControllerEvent.NudgeGrid(-1, 1));
        }
        return notes;
    }

    private Dictionary<int, ControllerEvent> DeckPresses(int deck)
    {
        var presses = new Dictionary<int, ControllerEvent>
        {
            [0x0B] = new ControllerEvent.PlayPressed(deck),
            [0x47] = new ControllerEvent.ShiftPlayPressed(deck),
            [0x0C] = new ControllerEvent.TransportCuePressed(deck, Shifted: false),
            [0x48] = new ControllerEvent.TransportCuePressed(deck, Shifted: true),
            [0x54] = new ControllerEvent.CueToggle(deck),
            [0x60] = new ControllerEvent.CycleTempoRange(deck),
            [0x3F] = new ControllerEvent.DeckShift(deck, true),
            [0x36] = new ControllerEvent.JogTouch(deck, true),
            [0x67] = new ControllerEvent.JogTouch(deck, true),
            [_expected.Sync] = new ControllerEvent.BeatSyncPressed(deck),
        };
        foreach (var (note, make) in _expected.Buttons(new DeckButtons())) presses.Add(note, make(deck));
        foreach (var (page, note) in _expected.PadButtons) presses.Add(note, new ControllerEvent.PadPageSelected(deck, page));
        return presses;
    }

    private Dictionary<int, ControllerEvent> DeckReleases(int deck) => new()
    {
        [0x0C] = new ControllerEvent.TransportCuePressed(deck, Shifted: false, Pressed: false),
        [0x48] = new ControllerEvent.TransportCuePressed(deck, Shifted: true, Pressed: false),
        [0x3F] = new ControllerEvent.DeckShift(deck, false),
        [0x36] = new ControllerEvent.JogTouch(deck, false),
        [0x67] = new ControllerEvent.JogTouch(deck, false),
    };

    private Dictionary<(int Channel, int Control), ControllerEvent> Controls(int value)
    {
        var plain = value / 127.0;
        var centred = value <= 64 ? value / 128.0 : 0.5 + (value - 64) / 126.0;
        var controls = new Dictionary<(int, int), ControllerEvent>
        {
            [(MixerChannel, 0x1F)] = new ControllerEvent.CrossfaderMoved(plain),
            [(MixerChannel, 0x17)] = new ControllerEvent.FilterMoved(0, plain),
            [(MixerChannel, 0x18)] = new ControllerEvent.FilterMoved(1, plain),
        };
        if (_expected.HasHeadphoneMix) controls.Add((MixerChannel, 0x0C), new ControllerEvent.HeadphoneMixMoved(plain));
        if (_expected.HasBrowseLoadAndTrim && value != 0)
            controls.Add((MixerChannel, 0x40), new ControllerEvent.BrowseRotated(value < 64 ? value : value - 128));
        for (var deck = 0; deck < 2; deck++)
        {
            var channel = deck + 1;
            controls.Add((channel, 0x00), new ControllerEvent.TempoMoved(deck, centred));
            controls.Add((channel, 0x07), new ControllerEvent.EqMoved(deck, EqBand.High, centred));
            controls.Add((channel, 0x0B), new ControllerEvent.EqMoved(deck, EqBand.Mid, centred));
            controls.Add((channel, 0x0F), new ControllerEvent.EqMoved(deck, EqBand.Low, centred));
            controls.Add((channel, 0x13), new ControllerEvent.ChannelVolumeMoved(deck, plain));
            if (_expected.HasBrowseLoadAndTrim) controls.Add((channel, 0x04), new ControllerEvent.TrimMoved(deck, centred));
            if (value == 64) continue;   // a wheel at rest
            controls.Add((channel, 0x22), new ControllerEvent.JogRotated(deck, value - 64, JogSource.TopPlatter));
            controls.Add((channel, _expected.ShiftPlatter), new ControllerEvent.JogRotated(deck, value - 64, JogSource.TopPlatter));
            controls.Add((channel, 0x21), new ControllerEvent.JogRotated(deck, value - 64, JogSource.SideRing));
            controls.Add((channel, 0x23), new ControllerEvent.JogRotated(deck, value - 64, JogSource.SideRing));
            if (_expected.ShiftRing is { } ring) controls.Add((channel, ring), new ControllerEvent.JogRotated(deck, value - 64, JogSource.SideRing));
        }
        return controls;
    }

    private byte[]? Light(int deck, LightFunction function) => _mapping.RenderLight(new ControllerLight(deck, function), true);

    private byte[]? Lit(int deck, int? note) => note is { } n ? [(byte)(0x90 + deck), (byte)n, 0x7F] : null;

    private byte[]? PadBytes(int deck, PadPage page, int pad, byte padValue, byte buttonValue)
    {
        List<byte> bytes = [];
        if (_expected.Pads.TryGetValue(page, out var first)) bytes.AddRange([(byte)(0x8F + _expected.PadChannels[deck]), (byte)(first + pad), padValue]);
        foreach (var like in _expected.ButtonsLitLikePads)
            if (like.Page == page && like.Pad == pad) bytes.AddRange([(byte)(0x90 + deck), like.Note, buttonValue]);
        return bytes.Count == 0 ? null : [.. bytes];
    }
}
