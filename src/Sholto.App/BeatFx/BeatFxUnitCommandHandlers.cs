using Sholto.Data.BeatFx;
using Sholto.Data;

namespace Sholto.App.BeatFx;

/// <summary>Executes the Beat FX section's commands on the one <see cref="IBeatFxUnit"/>.</summary>
public sealed class BeatFxUnitCommandHandlers(IBeatFxUnit unit) :
    ICommandHandler<ToggleBeatFx>,
    ICommandHandler<StepBeatFxSelect>,
    ICommandHandler<SetBeatFxLevel>,
    ICommandHandler<NudgeBeatFxLevel>,
    ICommandHandler<SetBeatFxChannel>,
    ICommandHandler<CycleBeatFxChannel>,
    ICommandHandler<StepBeatFxBeats>
{
    private readonly IBeatFxUnit _unit = unit;

    public void Handle(in ToggleBeatFx command) => _unit.Toggle();

    public void Handle(in StepBeatFxSelect command) => _unit.StepSelect(command.Steps);

    public void Handle(in SetBeatFxLevel command) => _unit.SetLevel(command.Level);

    public void Handle(in NudgeBeatFxLevel command) => _unit.NudgeLevel(command.Steps);

    public void Handle(in SetBeatFxChannel command) => _unit.SetChannel(command.Channel);

    public void Handle(in CycleBeatFxChannel command) => _unit.CycleChannel();

    public void Handle(in StepBeatFxBeats command) => _unit.StepBeats(command.Steps);
}
