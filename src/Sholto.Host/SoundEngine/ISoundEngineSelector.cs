using Sholto.App.Audio.Output;
using Sholto.Host.Crash;

namespace Sholto.Host.SoundEngine;

/// <summary>Picks the sound engine for this start.</summary>
public interface ISoundEngineSelector
{
    /// <summary><c>SHOLTO_AUDIO_ENGINE</c> wins when it is set. Otherwise <paramref name="saved"/> decides, except once after
    /// a run on the Rust engine that crashed or did not close properly; the saved choice stays as it is.</summary>
    SoundEngineStart Select(AudioEngineOptions options, string? saved, LastRun lastRun);
}
