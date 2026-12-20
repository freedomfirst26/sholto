namespace Sholto.Host;

/// <summary>Deletes daily log files that have aged out.</summary>
public interface ILogFileRetention
{
    void Prune();
}
