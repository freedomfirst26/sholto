namespace Sholto.App.Lifecycle;

/// <summary>Remembers Key lock per deck: restores each deck's saved state at startup and saves the user's
/// later choices.</summary>
public interface IKeyLockSettings
{
    /// <summary>Starts following both decks' Key lock choices and, on its own task, restores the saved
    /// states once the database has opened.</summary>
    void Start();
}
