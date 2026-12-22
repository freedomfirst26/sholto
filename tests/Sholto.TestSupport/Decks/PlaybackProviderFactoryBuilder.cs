using Microsoft.Extensions.Options;
using Sholto.App.Audio.Decks;
using Sholto.App.Audio.Decoding;
using Sholto.App.Audio.Tempo;
using Sholto.App.Audio.TimeStretch;

namespace Sholto.TestSupport.Decks;

internal sealed class PlaybackProviderFactoryBuilder
{
    public PlaybackProviderFactory Build()
    {
        var keyLock = Options.Create(new KeyLockOptions());
        return new(Options.Create(new LoopOptions()), Options.Create(new VarispeedOptions()), new KeyLockStretcherFactory(keyLock), keyLock);
    }
}
