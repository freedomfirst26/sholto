using Microsoft.Extensions.Options;
using Sholto.App.Audio;
using Sholto.App.Audio.TimeStretch;

namespace Sholto.TestSupport;

internal sealed class PlaybackProviderFactoryBuilder
{
    public PlaybackProviderFactory Build()
    {
        var keyLock = Options.Create(new KeyLockOptions());
        return new(Options.Create(new LoopOptions()), Options.Create(new VarispeedOptions()), new KeyLockStretcherFactory(keyLock), keyLock);
    }
}
