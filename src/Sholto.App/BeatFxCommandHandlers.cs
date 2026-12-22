using Sholto.App.BeatFx;
using Sholto.Data.BeatFx;
using Sholto.Data.Messaging;

namespace Sholto.App;

/// <summary>Executes the BEAT arrow commands: halve or double the length of whatever was touched last, the Beat FX unit's
/// selected effect or the deck's selected pad beat effect.</summary>
public sealed class BeatFxCommandHandlers(IBeatFxLengths lengths, IBeatFxUnit unit, IBeatArrowFocus focus) : ICommandHandler<ChangeBeatFxLength>
{
    private readonly IBeatFxLengths _lengths = lengths;
    private readonly IBeatFxUnit _unit = unit;
    private readonly IBeatArrowFocus _focus = focus;

    public void Handle(in ChangeBeatFxLength command)
    {
        if (_focus.BeatFxHasFocus) _unit.StepBeats(command.Steps);
        else _lengths.Step(command.Deck, command.Steps);
    }
}
