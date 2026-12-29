using Sholto.Data.Decks;
using Sholto.Data.Library;
using Sholto.Data.Messaging;

namespace Sholto.App.Performance;

/// <summary>Magnetic beat-snap: link state, the snap factor, and the engaged, release, quantize state machine. Handles
/// <see cref="SyncDeck"/> (the BEAT SYNC button) through <see cref="SyncTo"/>.
/// <para>While Magnalock is off (<see cref="IMagnalockSwitch"/>) the decks are never eligible, so <see cref="Factor"/> is 0
/// and nothing snaps, holds the wheel or glows by itself. <see cref="SyncTo"/> still locks, and that lock holds until it
/// breaks as usual.</para></summary>
public interface IMagnetSnap : ICommandHandler<SyncDeck>
{
    /// <summary>Raised whenever the link between the decks changes: Off, Eligible (tempos match) or Locked (snapped and holding).</summary>
    event Action<MagnetLink>? LinkChanged;

    /// <summary>0..1: 1 when both decks are playing and their nearest downbeats are in phase, 0 when out of
    /// the magnetic window or when the BPMs are not eligible.</summary>
    double Factor();

    /// <summary>True while a snapped lock is being held: the follower deck is slaved to the leader's tempo and its bar phase is kept at about 0.</summary>
    bool IsLocked { get; }

    /// <summary>Publish eligibility, run the engaged, release, quantize state machine, and push each deck's
    /// MagneticGlowSec. Reads the factor itself.</summary>
    void Update();

    /// <summary>BEAT SYNC: match <paramref name="deck"/>'s tempo to the other deck and phase-align its grid to
    /// the other deck's. Tempo only when the decks have different half/double corrections. False when
    /// either deck has no analysis, one is scratching, or a tempo is unknown.</summary>
    bool SyncTo(int deck);

    /// <summary>This deck's tempo was just set on purpose. The leader of a held lock keeps it: the follower follows. Any other
    /// deck is let go, and while both decks play nothing snaps by itself until the DJ jogs or presses BEAT SYNC.</summary>
    void Yield(int deck);
}
