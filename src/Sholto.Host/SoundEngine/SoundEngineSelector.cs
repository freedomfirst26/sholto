using Sholto.App.Audio.Output;
using Sholto.Host.Crash;

namespace Sholto.Host.SoundEngine;

/// <summary>See <see cref="ISoundEngineSelector"/>.</summary>
public sealed class SoundEngineSelector(IRustEngineRunMarker marker) : ISoundEngineSelector
{
    private const string On = "1";

    private readonly IRustEngineRunMarker _marker = marker;

    public SoundEngineStart Select(AudioEngineOptions options, string? saved, LastRun lastRun)
    {
        var chosen = saved == On;
        var wanted = options.SetByVariable ? options.Engine == AudioEngineKind.Native : chosen;
        var skipped = wanted && !options.SetByVariable && _marker.IsSet && (lastRun.Crashed || lastRun.StoppedUncleanly);
        var use = wanted && !skipped;
        // Cleared on the skipped run, so the one after it tries the Rust engine again.
        if (use) _marker.Set();
        else _marker.Clear();
        return new SoundEngineStart(chosen, use, options.SetByVariable, skipped);
    }
}
