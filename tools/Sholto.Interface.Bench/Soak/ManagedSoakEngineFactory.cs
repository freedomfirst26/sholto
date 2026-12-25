using Sholto.App.Audio.Decks;
using Sholto.App.Audio.Output;
using Sholto.App.Audio.Playback;
using Sholto.App.Audio.Recording;
using SoundFlow.Backends.MiniAudio;
using SoundFlow.Enums;
using SoundFlow.Structs;

namespace Sholto.Interface.Bench.Soak;

/// <summary>Builds the C# engine for one soak run. No playback device is opened.</summary>
public sealed class ManagedSoakEngineFactory(IDeckPlaybackFactory playbacks, ICueOutputRouterFactory routers,
    SoundFlowDeckFormat deckFormat, IMonotonicSleeper sleeper)
{
    private readonly IDeckPlaybackFactory _playbacks = playbacks;
    private readonly ICueOutputRouterFactory _routers = routers;
    private readonly SoundFlowDeckFormat _deckFormat = deckFormat;
    private readonly IMonotonicSleeper _sleeper = sleeper;

    public ISoakEngine Create(SoakShape shape)
    {
        var engine = new MiniAudioEngine();
        var decks = new IDeckPlayback[shape.Decks];
        for (int i = 0; i < decks.Length; i++)
        {
            decks[i] = _playbacks.Create(i);
            decks[i].AttachEngine(engine, _deckFormat.Value);
        }

        var deviceFormat = new AudioFormat
        {
            SampleRate = _deckFormat.Value.SampleRate,
            Channels = shape.Channels,
            Format = SampleFormat.F32,
        };
        var router = _routers.Create(engine, deviceFormat, [.. decks.Select(d => d.EngineDeck())], masterCueActive: false,
            new NullMasterTap(), headphoneMix: null);
        return new ManagedSoakEngine(engine, decks, router,
            new PacedRenderThread(router, _sleeper, shape, deviceFormat.SampleRate));
    }
}
