using Sholto.Data.Messaging;

namespace Sholto.Data.Health;

/// <summary>Something about the sound engine the DJ should be told, as one short sentence: the chosen engine could not
/// be used, it stopped, or the sound card went away. State, so a window built later is told too.</summary>
public readonly record struct AudioEngineNotice(string Message) : IStateEvent
{
    public int Slot => 0;
}
