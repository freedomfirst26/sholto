using Sholto.App.Decks;
using Sholto.App.Settings;

namespace Sholto.App.Lifecycle;

/// <summary>See <see cref="IAutoGainSettings"/>. One switch, <see cref="SettingsKeys.AutoGain"/>; an absent or
/// unreadable value keeps the default. The saved value is applied with <see cref="IDeckAutoGain.Restore"/>, which is
/// not saved back.</summary>
public sealed class AutoGainSettings(IDeckAutoGain autoGain, IPersistedSwitch saved) : IAutoGainSettings
{
    private readonly IDeckAutoGain _autoGain = autoGain;
    private readonly IPersistedSwitch _saved = saved;

    public void Start()
    {
        _autoGain.Chosen += _saved.Save;
        _saved.Restore(_autoGain.Restore);
    }
}
