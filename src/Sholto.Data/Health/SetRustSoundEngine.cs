using Sholto.Data.Messaging;

namespace Sholto.Data.Health;

/// <summary>Choose the experimental Rust sound engine, or Sholto's usual one, from the next start on. Nothing changes under
/// a playing deck. The choice is remembered and answered with <see cref="SoundEngineChanged"/>.</summary>
public readonly record struct SetRustSoundEngine(bool On, Origin Origin) : ICommand;
