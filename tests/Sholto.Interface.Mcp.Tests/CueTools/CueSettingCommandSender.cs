using Sholto.Data.Cues;
using Sholto.Data.Messaging;
using Sholto.Interface.Mcp.Snapshot;
using Sholto.Interface.Mcp.Tests.Doubles;

namespace Sholto.Interface.Mcp.Tests.CueTools;

/// <summary>Records every Command and, like the app, has the new cue in the snapshot before
/// <see cref="SetHotCueAtPlayhead"/> returns.</summary>
public sealed class CueSettingCommandSender(RecordingCommandSender recorder, IAppSnapshot snapshot, HotCue cue) : ICommandSender
{
    private readonly RecordingCommandSender _recorder = recorder;
    private readonly IAppSnapshot _snapshot = snapshot;
    private readonly HotCue _cue = cue;

    public void Send<T>(in T command) where T : struct, ICommand
    {
        _recorder.Send(command);
        if (command is SetHotCueAtPlayhead set) _snapshot.Deck(set.Deck).HotCues = [_cue];
    }
}
