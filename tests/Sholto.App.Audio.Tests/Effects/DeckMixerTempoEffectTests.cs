using Sholto.App.Audio.Decks;
using Sholto.App.Audio.Effects;
using Sholto.App.Audio.Loading;
using SoundFlow.Abstracts;
using Sholto.App.Audio.Tests.Signals;
using Sholto.TestSupport.Decks;

namespace Sholto.App.Audio.Tests.Effects;

/// <summary>DeckMixer pushes the deck's tempo to every <see cref="ITempoSyncedEffect"/> in the chain.</summary>
public sealed class DeckMixerTempoEffectTests
{
    private readonly TestSignals _s = new();

    [Fact]
    public void A_tempo_push_reaches_every_tempo_synced_effect()
    {
        var chain = new DeckEffectFactoryBuilder().Build().DeckChain.Select(f => f(null!, _s.Format)).ToList();
        var spy = new TempoSpyEffect(new EffectOutputStage(_s.Format));
        chain.Add(spy);
        float speed = 1f;
        var playback = new ChainPlaybackBuilder().Build();
        var mixer = new DeckMixer(playback, () => new TrackAnalysis(), () => speed);
        playback.AttachModifiers(chain);

        speed = 1.5f;
        mixer.OnPlaybackSpeedChanged(speed);

        Assert.Equal([DeckMixer.DefaultBpm * 1.5], spy.Tempos);
        var flanger = chain.OfType<FlangerEffect>().Single();
        Assert.Equal(flanger.Beats * 60.0 / (DeckMixer.DefaultBpm * 1.5), flanger.PeriodSeconds, 9);
    }
}
