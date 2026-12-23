using Sholto.App.Decks;

namespace Sholto.App.Performance;

public interface IMagnetLock
{
    bool IsLocked { get; }

    DateTime LockedAt { get; }

    bool Joins(IDeckSession follower, IDeckSession leader);

    void Engage(IDeckSession follower, IDeckSession leader);

    bool Hold();

    /// <summary>Drops the lock, if held, without touching either deck.</summary>
    void Release(string why);
}
