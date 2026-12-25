using Sholto.App.Audio.Decoding;
using Sholto.App.Audio.Native;

namespace Sholto.App.Audio.Native.Tests;

internal sealed class NoDecodingEngine : IDecodingEngine
{
    public void Attach(IEnumerable<INeedsAudioEngine> dependents)
    {
    }

    public void Dispose()
    {
    }
}
