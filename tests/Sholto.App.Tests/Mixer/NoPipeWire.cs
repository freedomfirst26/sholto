using Sholto.App.Audio.Output;
using Sholto.App.Audio.PipeWire;

namespace Sholto.App.Tests.Mixer;

/// <summary>A machine without PipeWire's tools: nothing is found and nothing is linked.</summary>
internal sealed class NoPipeWire : IPipeWireRouter
{
    public bool IsAvailable() => false;

    public string UnavailableReason => "test";

    public IReadOnlyList<(string Node, string Desc)> EnumerateSpeakerSinks(IControllerSoundCard exclude) => [];

    public string? FindControllerSink(IControllerSoundCard card) => null;

    public bool PrepareDirectChannelStream(IControllerSoundCard card) => false;

    public bool MapStreamChannels(string controllerNode, out string log)
    {
        log = "";
        return false;
    }

    public bool ApplyMasterRoute(string controllerNode, string speakerNode, out string log)
    {
        log = "";
        return false;
    }

    public void ResetMasterRoute(string controllerNode, IControllerSoundCard card)
    {
    }
}
