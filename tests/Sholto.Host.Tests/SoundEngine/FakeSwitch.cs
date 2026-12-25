using Sholto.App.Lifecycle;

namespace Sholto.Host.Tests.SoundEngine;

/// <summary>Records what is saved.</summary>
internal sealed class FakeSwitch : IPersistedSwitch
{
    public List<bool> Saved { get; } = [];

    public void Restore(Action<bool> apply)
    {
    }

    public void Save(bool on) => Saved.Add(on);
}
