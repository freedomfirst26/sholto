namespace Sholto.App.Lifecycle;

/// <summary>Remembers whether Magnalock is on: restores the saved choice at startup and saves the DJ's later
/// choices.</summary>
public interface IMagnalockSettings
{
    /// <summary>Starts following the Magnalock choice and, on its own task, restores the saved one once the database
    /// has opened.</summary>
    void Start();
}
