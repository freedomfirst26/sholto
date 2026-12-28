namespace Sholto.Host.SoundEngine;

/// <summary>What this start does about the sound engine.</summary>
/// <param name="Chosen">The saved choice is the Rust engine.</param>
/// <param name="UseRust">Try the Rust engine this run.</param>
/// <param name="SetByVariable"><c>SHOLTO_AUDIO_ENGINE</c> decided, not the saved choice.</param>
/// <param name="SkippedAfterCrash">The saved choice is the Rust engine, but it was in use when the last run ended badly, so
/// this run does without it.</param>
public sealed record SoundEngineStart(bool Chosen, bool UseRust, bool SetByVariable, bool SkippedAfterCrash);
