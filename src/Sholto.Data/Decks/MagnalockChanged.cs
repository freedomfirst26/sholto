using Sholto.Data.Messaging;

namespace Sholto.Data.Decks;

/// <summary>Magnalock is switched on or off (see <see cref="ToggleMagnalock"/>). State. How the decks are linked at the
/// moment is <see cref="Library.MagnetLinkChanged"/>.</summary>
public readonly record struct MagnalockChanged(bool On) : IStateEvent
{
    public int Slot => 0;
}
