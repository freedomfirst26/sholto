using Sholto.App.Analysis.Scheduling;
using Sholto.App.Audio.Output;
using Sholto.App.Audio.Scheduling;
using Sholto.App.Audio.Timing;
using Sholto.App.Decks;

namespace Sholto.Host.Configuration;

/// <summary>See <see cref="IEnvironmentOptionsFactory"/>. Built once, by <see cref="SholtoOptions"/>, over the
/// environment lookup.</summary>
public sealed class EnvironmentOptionsFactory(Func<string, string?> env) : IEnvironmentOptionsFactory
{
    private readonly Func<string, string?> _env = env;

    public ScratchOptions Scratch() => new() { Log = _env("SHOLTO_SCRATCH_LOG") == "1" };

    public AudioTimingOptions AudioTiming() => new() { Enabled = _env("SHOLTO_AUDIO_TIMING") != "0" };

    public BackgroundWorkOptions BackgroundWork() => new() { Enabled = _env("SHOLTO_BACKGROUND_PRIORITY") != "0" };

    public AudioPriorityOptions AudioPriority() => new() { Enabled = _env("SHOLTO_AUDIO_PRIORITY") != "0" };

    public AudioEngineOptions AudioEngine() => new()
    {
        Engine = _env("SHOLTO_AUDIO_ENGINE") == "native" ? AudioEngineKind.Native : AudioEngineKind.Managed,
        SetByVariable = !string.IsNullOrEmpty(_env("SHOLTO_AUDIO_ENGINE")),
    };

    public AudioOutputOptions AudioOutput()
    {
        var options = new AudioOutputOptions();
        if (int.TryParse(_env("SHOLTO_AUDIO_PERIOD_MS"), out var ms) && ms is >= 5 and <= 200) options.PeriodMs = ms;
        return options;
    }
}
