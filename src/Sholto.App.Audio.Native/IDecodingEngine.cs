using Sholto.App.Audio.Decoding;

namespace Sholto.App.Audio.Native;

/// <summary>Some decoders (FLAC) decode through a SoundFlow engine, which the native engine does not replace.</summary>
internal interface IDecodingEngine : IDisposable
{
    void Attach(IEnumerable<INeedsAudioEngine> dependents);
}
