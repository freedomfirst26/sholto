namespace Sholto.App.Lifecycle;

public interface IPersistedSwitch
{
    void Restore(Action<bool> apply);

    void Save(bool on);
}
