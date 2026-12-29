using Microsoft.Extensions.Options;
using Sholto.App.Analysis.Pooling;
using Sholto.App.Analysis.Samples;
using Sholto.App.Analysis.Stems;
using Sholto.App.Audio.Decks;
using Sholto.App.Audio.Decoding;
using Sholto.App.Audio.Playback;

namespace Sholto.Interface.Bench.Soak;

/// <inheritdoc cref="ISoakPresser"/>
/// <remarks>Stems go on every even deck and on the last, which is the one loaded again and again.</remarks>
public sealed class SoakPresser(ISoakTracks tracks, IOptions<SoakOptions> options) : ISoakPresser
{
    private const double Bpm = 128;
    // Half a second of interleaved stereo at 48 kHz.
    private const long LoopSamples = 48_000;
    private const double SeekWithin = 0.7;
    private const double RewindAfter = 0.8;
    private const int ActionCount = 6;

    private readonly string[] _holdable = ["echo", "roll", "crush", "trans", "reverb", "flanger", "filtersweep"];
    private readonly ISoakTracks _tracks = tracks;
    private readonly SoakOptions _options = options.Value;
    private readonly List<SoakDeckState> _states = [];
    private ISoakEngine? _engine;
    private Random _random = new(0);
    private TimeSpan _nextPress;
    private TimeSpan _nextLoad;
    private Task<IPreparedStems>? _preparing;
    private StemSamples? _preparingStems;

    public long Refused { get; private set; }

    public string? FirstRefusal { get; private set; }

    public void Start(ISoakEngine engine, int decks)
    {
        _engine = engine;
        _random = new Random(_options.Seed);
        _nextPress = _options.PressInterval;
        _nextLoad = _options.LoadInterval;
        _preparing = null;
        Refused = 0;
        FirstRefusal = null;
        _states.Clear();
        for (int i = 0; i < decks; i++)
        {
            _states.Add(new SoakDeckState());
            var playback = engine.Deck(i);
            Load(i);
            if (i % 2 == 0 || i == decks - 1)
            {
                var stems = Stems(i);
                Switch(i, playback.PrepareStems(stems), stems);
            }
            playback.SetMasterGain(1f / decks);
            playback.SetCue(i == 0);
            playback.Play();
        }
    }

    public void Tick(TimeSpan elapsed)
    {
        int last = _states.Count - 1;
        if (_preparing is { IsCompleted: true } prepared)
        {
            _preparing = null;
            var stems = _preparingStems!;
            Order(() => Switch(last, prepared.GetAwaiter().GetResult(), stems));
        }
        if (elapsed >= _nextLoad && _preparing is null)
        {
            _nextLoad = elapsed + _options.LoadInterval;
            Order(() => Reload(last));
        }
        for (int i = 0; i < _states.Count; i++)
        {
            int deck = i;
            Order(() => KeepPlaying(deck));
        }
        if (elapsed >= _nextPress)
        {
            _nextPress = elapsed + _options.PressInterval;
            int deck = _random.Next(_states.Count);
            int action = _random.Next(ActionCount);
            Order(() => Press(deck, action));
        }
    }

    public void Finish()
    {
        if (_preparing is null) return;
        var preparing = _preparing;
        _preparing = null;
        Order(() => preparing.GetAwaiter().GetResult().Dispose());
        _preparingStems?.Release();
    }

    // An order that throws is counted, not fatal: the soak goes on and reports it.
    private void Order(Action order)
    {
        try
        {
            order();
        }
        catch (Exception ex)
        {
            Refused++;
            FirstRefusal ??= ex.Message;
        }
    }

    private IDeckPlayback Deck(int index) => _engine!.Deck(index);

    private void Load(int index)
    {
        var playback = Deck(index);
        var state = _states[index];
        state.Looping = false;
        state.Held = null;
        Array.Fill(state.StemGains, 1f);
        playback.LoadTrack(new AudioSamples(new PooledBuffer<float>(_tracks.For(index).Track),
            AudioFileDecoder.TargetSampleRate, AudioFileDecoder.TargetChannels));
        playback.SetSpeed(state.Speed);
        playback.SetTempoSpeed(state.Speed);
        playback.SetKeyLock(state.KeyLock);
        playback.ResetEffect(null);
        playback.SetGrid(0.0, 60.0 / Bpm);
        playback.SetEffectTempo(Bpm, includeEcho: true);
    }

    private StemSamples Stems(int index)
    {
        var parts = _tracks.For(index).Stems;
        return new StemSamples(parts[0], parts[1], parts[2], parts[3]);
    }

    private void Switch(int index, IPreparedStems prepared, StemSamples stems)
    {
        var state = _states[index];
        prepared.SetSpeed(state.Speed);
        prepared.SetKeyLock(state.KeyLock);
        for (int i = 0; i < state.StemGains.Length; i++) prepared.SetGain(i, state.StemGains[i]);
        Deck(index).SwitchToStems(prepared, stems);
    }

    // As the app loads: the track goes on at once, its stems are prepared on a worker and switched in when ready.
    private void Reload(int index)
    {
        var playback = Deck(index);
        playback.Pause();
        Load(index);
        playback.Play();
        var stems = Stems(index);
        _preparingStems = stems;
        _preparing = Task.Run(() => playback.PrepareStems(stems));
    }

    private void KeepPlaying(int index)
    {
        var playback = Deck(index);
        if (playback.IsPlaying && playback.PositionSamples < playback.LengthSamples * RewindAfter) return;
        playback.Seek(TimeSpan.Zero);
        playback.Play();
    }

    private void Press(int index, int action)
    {
        var playback = Deck(index);
        var state = _states[index];
        switch (action)
        {
            case 0:
                playback.Seek(TimeSpan.FromSeconds(_random.NextDouble() * SeekWithin * playback.DurationSeconds));
                break;
            case 1:
                if (!playback.HasStems) break;
                long start = playback.PositionSamples / 2 * 2;
                if (!state.Looping && start + LoopSamples >= playback.LengthSamples) break;
                state.Looping = !state.Looping;
                playback.SetLoop(state.Looping ? new LoopRegion(start, start + LoopSamples) : null);
                break;
            case 2:
                if (!playback.HasStems) break;
                int stem = _random.Next(state.StemGains.Length);
                state.StemGains[stem] = state.StemGains[stem] > 0f ? 0f : 1f;
                playback.SetStemGain(stem, state.StemGains[stem]);
                break;
            case 3:
                // One effect held at a time: the press after next lets go.
                if (state.Held is { } held)
                {
                    playback.SetEffectParam(held, 0, 0);
                    state.Held = null;
                }
                else
                {
                    state.Held = _holdable[_random.Next(_holdable.Length)];
                    playback.SetEffectParam(state.Held, 0, 1);
                }
                break;
            case 4:
                playback.SetEffectParam("filter", 0, _random.NextDouble());
                break;
            default:
                state.Speed = 0.92f + (float)_random.NextDouble() * 0.16f;
                state.KeyLock = _random.Next(2) == 0;
                playback.SetKeyLock(state.KeyLock);
                playback.SetSpeed(state.Speed);
                playback.SetTempoSpeed(state.Speed);
                break;
        }
    }
}
