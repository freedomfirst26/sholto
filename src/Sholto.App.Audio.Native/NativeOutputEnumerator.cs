using Sholto.App.Audio.Output;

namespace Sholto.App.Audio.Native;

/// <summary>The sound cards. The app lists them before there is an engine and while one is playing, and only an engine can
/// list them, so one is created for the question and destroyed again. It opens no device.</summary>
internal sealed class NativeOutputEnumerator(INativeEngineApi api, sh_engine_config config) : IAudioOutputEnumerator
{
    private readonly INativeEngineApi _api = api;
    private readonly sh_engine_config _config = config;

    public IReadOnlyList<AudioDevice> EnumerateOutputs()
    {
        var status = _api.Create(_config, out var engine);
        if (status != NativeMethods.SH_OK || engine == 0)
            throw new InvalidOperationException($"could not list sound cards: no engine ({status}): {_api.LastError()}");
        try
        {
            status = _api.ListDevices(engine, out var devices);
            if (status != NativeMethods.SH_OK)
                throw new InvalidOperationException($"could not list sound cards ({status}): {_api.LastError()}");
            return [.. devices.Select(d => new AudioDevice(d.Name, d.IsDefault))];
        }
        finally
        {
            _api.Destroy(engine);
        }
    }
}
