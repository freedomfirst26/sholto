using Sholto.App.Performance;
using Sholto.App.Settings;

namespace Sholto.App.Lifecycle;

/// <summary>See <see cref="IMagnalockSettings"/>. One switch, <see cref="SettingsKeys.Magnalock"/>; an absent or
/// unreadable value keeps the default. The saved value is applied with <see cref="IMagnalockSwitch.Restore"/>, which is
/// not saved back.</summary>
public sealed class MagnalockSettings(IMagnalockSwitch magnalock, IPersistedSwitch saved) : IMagnalockSettings
{
    private readonly IMagnalockSwitch _magnalock = magnalock;
    private readonly IPersistedSwitch _saved = saved;

    public void Start()
    {
        _magnalock.Chosen += _saved.Save;
        _saved.Restore(_magnalock.Restore);
    }
}
