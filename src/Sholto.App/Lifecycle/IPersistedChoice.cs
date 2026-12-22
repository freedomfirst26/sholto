namespace Sholto.App.Lifecycle;

public interface IPersistedChoice
{
    void Restore(Action<string?> apply);

    void Save(string value);
}
