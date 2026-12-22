namespace Sholto.App.Lifecycle;

public sealed class PersistedSwitch(IPersistedChoice choice) : IPersistedSwitch
{
    private const string On = "1";
    private const string Off = "0";

    private readonly IPersistedChoice _choice = choice;

    public void Restore(Action<bool> apply) => _choice.Restore(saved =>
    {
        if (saved is On or Off) apply(saved == On);
    });

    public void Save(bool on) => _choice.Save(on ? On : Off);
}
