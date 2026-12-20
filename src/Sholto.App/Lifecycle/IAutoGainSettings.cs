namespace Sholto.App.Lifecycle;

/// <summary>Remembers whether auto gain is on: restores the saved choice at startup and saves the DJ's later
/// choices.</summary>
public interface IAutoGainSettings
{
    /// <summary>Starts following the auto gain choice and, on its own task, restores the saved one once the database
    /// has opened.</summary>
    void Start();
}
