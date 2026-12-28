using Sholto.App.Analysis.Scheduling;
using Sholto.App.Audio.Output;
using Sholto.App.Audio.Scheduling;
using Sholto.App.Audio.Timing;
using Sholto.App.Decks;

namespace Sholto.Host.Configuration;

/// <summary>Builds the options that an environment variable can change.</summary>
public interface IEnvironmentOptionsFactory
{
    /// <summary>The defaults, with <see cref="ScratchOptions.Log"/> on only when the <c>SHOLTO_SCRATCH_LOG</c>
    /// environment variable is exactly <c>1</c>.</summary>
    ScratchOptions Scratch();

    /// <summary>On, unless the <c>SHOLTO_AUDIO_TIMING</c> environment variable is exactly <c>0</c>.</summary>
    AudioTimingOptions AudioTiming();

    /// <summary>On, unless <c>SHOLTO_BACKGROUND_PRIORITY</c> is exactly <c>0</c> (the A/B baseline: analysis runs at
    /// normal priority and is never paused).</summary>
    BackgroundWorkOptions BackgroundWork();

    /// <summary>On, unless <c>SHOLTO_AUDIO_PRIORITY</c> is exactly <c>0</c> (the A/B baseline).</summary>
    AudioPriorityOptions AudioPriority();

    /// <summary>The defaults, with the period replaced by <c>SHOLTO_AUDIO_PERIOD_MS</c> when that is a whole number
    /// from 5 to 200.</summary>
    AudioOutputOptions AudioOutput();

    /// <summary>The C# engine, or the Rust one when <c>SHOLTO_AUDIO_ENGINE</c> is <c>native</c>;
    /// <see cref="AudioEngineOptions.SetByVariable"/> when it is set at all.</summary>
    AudioEngineOptions AudioEngine();
}
