using Sholto.Host.SoundEngine;

namespace Sholto.Host.Tests.SoundEngine;

/// <summary>The Rust engine's note, in memory.</summary>
internal sealed class FakeRunMarker(bool set) : IRustEngineRunMarker
{
    public bool IsSet { get; private set; } = set;

    public void Set() => IsSet = true;

    public void Clear() => IsSet = false;
}
