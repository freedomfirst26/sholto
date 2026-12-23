using Sholto.Data.BeatFx;
using Sholto.Data.Messaging;
using Sholto.Interface.Mcp.Snapshot;

namespace Sholto.Interface.Mcp.Tests.EffectTools;

/// <summary>Records Commands and, like the app, moves the selected Beat FX on during each
/// <see cref="StepBeatFxSelect"/>, wrapping at the end.</summary>
public sealed class SteppingBeatFxSender(MixSnapshot mix, IReadOnlyList<string> effectIds) : ICommandSender
{
    private readonly MixSnapshot _mix = mix;
    private readonly IReadOnlyList<string> _effectIds = effectIds;

    public List<object> Sent { get; } = [];

    public void Send<T>(in T command) where T : struct, ICommand
    {
        Sent.Add(command);
        if (command is not StepBeatFxSelect step) return;
        int index = (_mix.BeatFx.Index + step.Steps) % _effectIds.Count;
        _mix.BeatFx = _mix.BeatFx with { Index = index, EffectId = _effectIds[index] };
    }
}
