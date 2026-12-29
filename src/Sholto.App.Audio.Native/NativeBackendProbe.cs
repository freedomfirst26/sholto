using Sholto.App.Audio.Output;

namespace Sholto.App.Audio.Native;

/// <summary>The C interface does not say which sound system the engine opened, so the "device started" line names
/// the engine.</summary>
internal sealed class NativeBackendProbe : IAudioBackendProbe
{
    public string? ActiveBackend() => "native engine";
}
