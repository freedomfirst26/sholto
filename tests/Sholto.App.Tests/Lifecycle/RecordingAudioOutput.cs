using MasterRoute = Sholto.App.Audio.Output.MasterRoute;
using Sholto.App.Lifecycle;

namespace Sholto.App.Tests.Lifecycle;

/// <summary>Records what the lifecycle asked the audio engine to do. Each start or switch reports master on
/// the device asked for (on the controller when none), unless <see cref="NextRoute"/> says otherwise.</summary>
internal sealed class RecordingAudioOutput : IAudioOutput
{
    private bool _started;

    /// <summary>True once the start is fully recorded: tests poll this from another thread and then read
    /// <see cref="StartedOn"/>, so it is published last.</summary>
    public bool Started => Volatile.Read(ref _started);
    public string? StartedOn { get; private set; }
    public string? SwitchedTo { get; private set; }
    public bool Stopped { get; private set; }

    /// <summary>What <see cref="IAudioOutput.HasStopped"/> answers: the engine faulted or lost its card.</summary>
    public bool HasStopped { get; set; }

    /// <summary>How many switches were asked for, so a test can tell one switch from two.</summary>
    public int SwitchCount { get; private set; }

    /// <summary>What the next start or switch reports instead of the default, e.g. a failed route.</summary>
    public MasterRoute? NextRoute { get; set; }

    /// <summary>When set, starting the engine records the start and then throws this.</summary>
    public Exception? StartFails { get; set; }

    public Task<MasterRoute> StartAsync(string? deviceName)
    {
        StartedOn = deviceName;
        Volatile.Write(ref _started, true);
        if (StartFails is { } failure) return Task.FromException<MasterRoute>(failure);
        return Task.FromResult(Route(deviceName));
    }

    public Task<MasterRoute> SwitchAsync(string deviceName)
    {
        SwitchedTo = deviceName;
        SwitchCount++;
        return Task.FromResult(Route(deviceName));
    }

    public void Stop() => Stopped = true;

    private MasterRoute Route(string? deviceName)
    {
        var route = NextRoute ?? (deviceName is null
            ? new MasterRoute(AppLifecycleRig.ControllerCard, "no separate speaker chosen")
            : new MasterRoute(deviceName, "routed"));
        NextRoute = null;
        return route;
    }
}
