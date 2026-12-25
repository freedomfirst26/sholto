using Sholto.Data.Messaging;

namespace Sholto.Data.Health;

/// <summary>Which sound engine plays and which one is chosen. State: a late subscriber is told the current one.</summary>
/// <param name="RustChosen">The saved choice: the Rust engine from the next start.</param>
/// <param name="RustPlaying">The Rust engine is the one this run plays through.</param>
/// <param name="SetByVariable"><c>SHOLTO_AUDIO_ENGINE</c> is set, so it decides and the saved choice is not used.</param>
public readonly record struct SoundEngineChanged(bool RustChosen, bool RustPlaying, bool SetByVariable) : IStateEvent
{
    public int Slot => 0;
}
