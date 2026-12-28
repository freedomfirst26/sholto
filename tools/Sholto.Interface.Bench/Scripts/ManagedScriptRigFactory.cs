using Sholto.App.Audio.Decks;
using Sholto.App.Audio.Output;
using Sholto.App.Audio.Playback;
using Sholto.App.Audio.Recording;
using SoundFlow.Backends.MiniAudio;
using SoundFlow.Enums;
using SoundFlow.Structs;

namespace Sholto.Interface.Bench.Scripts;

/// <summary>Builds the C# engine's rig. No playback device is opened.</summary>
public sealed class ManagedScriptRigFactory(IDeckPlaybackFactory playbacks, ICueOutputRouterFactory routers, SoundFlowDeckFormat deckFormat)
    : IScriptRigFactory
{
    private readonly IDeckPlaybackFactory _playbacks = playbacks;
    private readonly ICueOutputRouterFactory _routers = routers;
    private readonly SoundFlowDeckFormat _deckFormat = deckFormat;

    public IScriptRig Create(int decks, int channels)
    {
        var engine = new MiniAudioEngine();
        var built = new IDeckPlayback[decks];
        for (int i = 0; i < decks; i++)
        {
            built[i] = _playbacks.Create(i);
            built[i].AttachEngine(engine, _deckFormat.Value);
        }

        var deviceFormat = new AudioFormat
        {
            SampleRate = _deckFormat.Value.SampleRate,
            Channels = channels,
            Format = SampleFormat.F32,
        };
        var router = _routers.Create(engine, deviceFormat, [.. built.Select(d => d.EngineDeck())], masterCueActive: false,
            new NullMasterTap(), headphoneMix: null);
        return new ManagedScriptRig(engine, built, router);
    }
}
