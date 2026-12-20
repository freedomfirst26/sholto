using Sholto.Data;
using Sholto.Data.BeatFx;

namespace Sholto.App.Tests;

/// <summary>Stands in for the Beat FX handlers in <see cref="CommandHandlersFactoryTests"/>: the Beat FX commands exist
/// (plan T1) before <c>CommandHandlersFactory</c> registers their handlers (plan T3). Remove once it does.</summary>
internal sealed class PendingBeatFxHandler :
    ICommandHandler<ToggleBeatFx>,
    ICommandHandler<StepBeatFxSelect>,
    ICommandHandler<SetBeatFxLevel>,
    ICommandHandler<NudgeBeatFxLevel>,
    ICommandHandler<SetBeatFxChannel>,
    ICommandHandler<CycleBeatFxChannel>,
    ICommandHandler<StepBeatFxBeats>
{
    public void Handle(in ToggleBeatFx command)
    {
    }

    public void Handle(in StepBeatFxSelect command)
    {
    }

    public void Handle(in SetBeatFxLevel command)
    {
    }

    public void Handle(in NudgeBeatFxLevel command)
    {
    }

    public void Handle(in SetBeatFxChannel command)
    {
    }

    public void Handle(in CycleBeatFxChannel command)
    {
    }

    public void Handle(in StepBeatFxBeats command)
    {
    }
}
