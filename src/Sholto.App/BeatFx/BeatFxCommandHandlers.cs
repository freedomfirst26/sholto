using Sholto.Data.BeatFx;
using Sholto.Data.Messaging;

namespace Sholto.App.BeatFx;

/// <summary>Executes the Beat FX section's commands on the one <see cref="IBeatFxUnit"/>, and the BEAT arrow commands:
/// halve or double the length of whatever was touched last, the unit's selected effect or the deck's selected pad beat
/// effect.</summary>
public sealed class BeatFxCommandHandlers(IBeatFxLengths lengths, IBeatFxUnit unit, IBeatArrowFocus focus) :
    ICommandHandler<ChangeBeatFxLength>,
    ICommandHandler<ToggleBeatFx>,
    ICommandHandler<StepBeatFxSelect>,
    ICommandHandler<SetBeatFxLevel>,
    ICommandHandler<NudgeBeatFxLevel>,
    ICommandHandler<SetBeatFxChannel>,
    ICommandHandler<CycleBeatFxChannel>
{
    private readonly IBeatFxLengths _lengths = lengths;
    private readonly IBeatFxUnit _unit = unit;
    private readonly IBeatArrowFocus _focus = focus;

    public void Handle(in ChangeBeatFxLength command)
    {
        if (_focus.BeatFxHasFocus) _unit.StepBeats(command.Steps);
        else _lengths.Step(command.Deck, command.Steps);
    }

    public void Handle(in ToggleBeatFx command) => _unit.Toggle();

    public void Handle(in StepBeatFxSelect command) => _unit.StepSelect(command.Steps);

    public void Handle(in SetBeatFxLevel command) => _unit.SetLevel(command.Level);

    public void Handle(in NudgeBeatFxLevel command) => _unit.NudgeLevel(command.Steps);

    public void Handle(in SetBeatFxChannel command) => _unit.SetChannel(command.Channel);

    public void Handle(in CycleBeatFxChannel command) => _unit.CycleChannel();
}
