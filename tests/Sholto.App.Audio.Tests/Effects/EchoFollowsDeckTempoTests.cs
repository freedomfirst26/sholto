using Sholto.App.Analysis.Analyzers;
using Sholto.App.Audio.Decks;
using Sholto.App.Audio.Effects;
using Sholto.App.Audio.Loading;
using Sholto.App.Audio.Tests.Signals;
using Sholto.TestSupport.Decks;
using SoundFlow.Abstracts;

namespace Sholto.App.Audio.Tests.Effects;

/// <summary>The echo pad repeats at the deck's own tempo from the moment it is pressed, measured on the sound: one click goes in and
/// the distance to its first repeat is half a beat.</summary>
public sealed class EchoFollowsDeckTempoTests
{
    private const double Bpm = 174;
    private const double DefaultBeats = 0.5;

    private readonly TestSignals _s = new();
    private readonly TrackAnalysis _analysis = new();
    private readonly DeckMixer _mixer;
    private readonly SoundModifier _echo;
    private float _speed = 1f;

    public EchoFollowsDeckTempoTests()
    {
        var chain = new DeckEffectFactoryBuilder().Build().DeckChain.Select(make => make(null!, _s.Format)).ToList();
        _echo = chain.OfType<EchoEffect>().Single();
        var playback = new ChainPlaybackBuilder().Build();
        _mixer = new DeckMixer(playback, () => _analysis, () => _speed);
        playback.AttachModifiers(chain);
        _analysis.Set(new BasicAnalysis(null!, Bpm, [0, 60 / Bpm], [0]));
        _mixer.OnAnalysisUpdated();   // the track was analysed long before the pad is pressed
    }

    [Fact]
    public void The_first_press_echoes_at_the_tracks_tempo_not_at_the_default()
    {
        _mixer.SetEcho(true);

        AssertRepeatsAt(Bpm);   // 172 ms; at the 128 default it would be 234 ms
    }

    [Fact]
    public void A_tempo_change_while_the_pad_is_held_moves_the_repeats_with_it()
    {
        _mixer.SetEcho(true);

        SetSpeed(1.08f);

        AssertRepeatsAt(Bpm * 1.08);
    }

    [Fact]
    public void A_press_after_a_tempo_change_uses_the_new_tempo_not_the_last_presses()
    {
        _mixer.SetEcho(true);
        _mixer.SetEcho(false);

        SetSpeed(0.92f);
        _mixer.SetEcho(true);

        AssertRepeatsAt(Bpm * 0.92);
    }

    private void SetSpeed(float speed)
    {
        _speed = speed;
        _mixer.OnPlaybackSpeedChanged(speed);
    }

    private void AssertRepeatsAt(double bpm)
    {
        // Half a second of silence first: the input feed ramps up and anything older has rung out.
        _s.Run([_echo], _s.Silence(0.5));
        var click = _s.Silence(1);
        click[0] = click[1] = 1f;
        var heard = _s.Left(_s.Run([_echo], click));
        int first = Array.FindIndex(heard, 1, x => MathF.Abs(x) > 0.1f);
        Assert.InRange(first, (DefaultBeats * 60 / bpm * TestSignals.Rate) - 1, (DefaultBeats * 60 / bpm * TestSignals.Rate) + 1);
    }
}
