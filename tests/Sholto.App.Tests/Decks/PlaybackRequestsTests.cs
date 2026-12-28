using Sholto.App.Audio.Playback;
using Sholto.App.Audio.Decks;
using Sholto.App.Audio.Effects;
using Sholto.App.Audio.Loading;
using Sholto.App.Audio.Scratching;
using Sholto.App.Audio.Stems;
using Sholto.App.Audio.Tempo;
using Sholto.App.Decks;

namespace Sholto.App.Tests.Decks;

/// <summary>PLAY presses through <see cref="PlaybackRequests"/>: a CUE or hot-cue preview in progress is latched and nothing
/// else happens; with no preview, a playing scratch-capable deck brakes and any other deck toggles play.</summary>
public class PlaybackRequestsTests
{
    /// <summary>Scripted ports whose scratch control can say it is scratch-capable.</summary>
    private sealed class ScratchablePorts(ScriptedPorts inner, bool canScratch) : IDeckPorts, IDeckScratch
    {
        private readonly ScriptedPorts _inner = inner;
        private readonly bool _canScratch = canScratch;

        public ITransportControl Transport => _inner.Transport;
        public IDeckLooping Looping => _inner.Looping;
        public IDeckBeatgrid Beatgrid => _inner.Beatgrid;
        public IDeckTempo Tempo => _inner.Tempo;
        public IDeckMixer Mixer => _inner.Mixer;
        public IDeckEffects Effects => _inner.Effects;
        public IStemControl Stems => _inner.Stems;
        public IDeckVocalEdits VocalEdits => _inner.VocalEdits;
        public ITrackLoading Loading => _inner.Loading;
        public IDeckScratch Scratch => this;
        public IDeckPlayhead Playhead => _inner.Playhead;
        public IDeckReset Reset => _inner.Reset;
        public IDeckPlayback Playback => _inner.Playback;

        public bool CanScratch => _canScratch;
        public void ScratchRate(double rate) { }
        public void EndScratch() { }
        public void EndScratch(bool keepPlaying) { }
    }

    private readonly List<int> _brakes = [];
    private ScriptedPorts _ports = null!;
    private IDeckSession _deck = null!;
    private PlaybackRequests _playback = null!;

    private void Build(bool canScratch, bool playing)
    {
        _ports = new ScriptedPorts(new TestDeckFactory().Create());
        _ports.ScriptedLoading.IsPlaying = playing;
        _deck = new DeckSessionRig(new ScratchablePorts(_ports, canScratch)).Session;
        var deck2 = new DeckSessionRig(new ScriptedPorts(new TestDeckFactory().Create())).Session;
        _playback = new PlaybackRequests(new DeckPair(_deck, deck2));
        _playback.BrakePauseRequested += _brakes.Add;
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void PLAY_during_a_preview_latches_it_and_neither_toggles_nor_brakes(bool canScratch)
    {
        Build(canScratch, playing: true);
        _deck.Preview.TakeForPad(0);

        _playback.OnPlayPressed(0);

        Assert.False(_deck.Preview.IsOn);
        Assert.Empty(_brakes);
        Assert.Equal(0, _ports.Spy.TogglePlayCalls);
        Assert.True(_ports.ScriptedLoading.IsPlaying);
    }

    [Fact]
    public void PLAY_with_no_preview_on_a_playing_scratch_capable_deck_brakes()
    {
        Build(canScratch: true, playing: true);

        _playback.OnPlayPressed(0);

        Assert.Equal([0], _brakes);
        Assert.Equal(0, _ports.Spy.TogglePlayCalls);
    }

    [Fact]
    public void PLAY_with_no_preview_on_a_playing_deck_that_cannot_scratch_pauses()
    {
        Build(canScratch: false, playing: true);

        _playback.OnPlayPressed(0);

        Assert.Empty(_brakes);
        Assert.Equal(1, _ports.Spy.TogglePlayCalls);
        Assert.False(_ports.ScriptedLoading.IsPlaying);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void PLAY_with_no_preview_on_a_paused_deck_starts_it(bool canScratch)
    {
        Build(canScratch, playing: false);

        _playback.OnPlayPressed(0);

        Assert.Empty(_brakes);
        Assert.Equal(1, _ports.Spy.TogglePlayCalls);
        Assert.True(_ports.ScriptedLoading.IsPlaying);
    }
}
