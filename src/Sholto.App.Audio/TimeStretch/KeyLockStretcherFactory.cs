using Microsoft.Extensions.Options;

namespace Sholto.App.Audio.TimeStretch;

/// <summary>Builds <see cref="KeyLockStretcher"/>s sized from <see cref="KeyLockOptions"/>.</summary>
public sealed class KeyLockStretcherFactory(IOptions<KeyLockOptions> options) : IKeyLockStretcherFactory
{
    private readonly IOptions<KeyLockOptions> _options = options;

    public IKeyLockStretcher Create() => new KeyLockStretcher(_options);
}
