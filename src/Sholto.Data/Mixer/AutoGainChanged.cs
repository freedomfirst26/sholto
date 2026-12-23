using Sholto.Data.Messaging;

namespace Sholto.Data.Mixer;

/// <summary>Whether auto gain is on (see <see cref="SetAutoGain"/>). State: a late subscriber is told the current
/// value, so a settings view opened at any time shows it.</summary>
public readonly record struct AutoGainChanged(bool On) : IStateEvent
{
    public int Slot => 0;
}
