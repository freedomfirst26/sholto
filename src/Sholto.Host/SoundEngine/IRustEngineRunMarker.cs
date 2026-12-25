namespace Sholto.Host.SoundEngine;

/// <summary>Remembers, across runs, that the last start used the Rust sound engine. Written at once and not to the library
/// database, because a crash may come before that is open. Never throws.</summary>
public interface IRustEngineRunMarker
{
    bool IsSet { get; }

    void Set();

    void Clear();
}
