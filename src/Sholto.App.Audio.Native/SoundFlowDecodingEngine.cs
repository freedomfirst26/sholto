using Sholto.App.Audio.Decoding;
using SoundFlow.Backends.MiniAudio;

namespace Sholto.App.Audio.Native;

/// <summary>A SoundFlow engine that opens no device, made when first asked for, for the decoders alone.</summary>
internal sealed class SoundFlowDecodingEngine : IDecodingEngine
{
    private MiniAudioEngine? _engine;

    public void Attach(IEnumerable<INeedsAudioEngine> dependents)
    {
        _engine ??= new MiniAudioEngine();
        foreach (var dependent in dependents) dependent.AttachEngine(_engine);
    }

    public void Dispose()
    {
        _engine?.Dispose();
        _engine = null;
    }
}
