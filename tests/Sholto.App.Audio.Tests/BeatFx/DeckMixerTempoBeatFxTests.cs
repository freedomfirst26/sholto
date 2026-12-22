using Sholto.App.Audio.Decks;
using Sholto.App.Audio.Effects;
using Sholto.App.Audio.Loading;
using Sholto.App.Audio.BeatFx;
using SoundFlow.Abstracts;
using Sholto.App.Audio.Tests.Signals;
using Sholto.TestSupport.Decks;

namespace Sholto.App.Audio.Tests.BeatFx;

/// <summary>DeckMixer pushes the deck's tempo to every <see cref="ITempoSyncedEffect"/> in the chain, the Beat FX rack
/// included.</summary>
public sealed class DeckMixerTempoBeatFxTests
{
    private readonly TestSignals _s = new();

    [Fact]
    public void A_tempo_push_reaches_every_tempo_synced_effect_and_the_rack()
    {
        var chain = new DeckEffectFactoryBuilder().Build().DeckChain.Select(f => f(null!, _s.Format)).ToList();
        var spy = new TempoSpyEffect(new EffectOutputStage(_s.Format));
        chain.Add(spy);
        float speed = 1f;
        var mixer = new DeckMixer(() => new TrackAnalysis(), () => speed);
        mixer.AttachModifiers(chain);

        speed = 1.5f;
        mixer.OnPlaybackSpeedChanged(speed);

        Assert.Equal([DeckMixer.DefaultBpm * 1.5], spy.Tempos);
        var rack = chain.OfType<BeatFxRack>().Single();
        var flanger = rack.Members.OfType<FlangerEffect>().Single();
        Assert.Equal(flanger.Beats * 60.0 / (DeckMixer.DefaultBpm * 1.5), flanger.PeriodSeconds, 9);
    }
}
