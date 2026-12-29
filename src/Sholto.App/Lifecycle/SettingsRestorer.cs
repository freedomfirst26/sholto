using Sholto.App.Performance;
using Sholto.Data.Appearance;
using Sholto.Data.Messaging;
using System.Globalization;

namespace Sholto.App.Lifecycle;

/// <summary>See <see cref="ISettingsRestorer"/>: restores and saves the theme, waveform style and backspin
/// time and distance. Each is an <see cref="IPersistedChoice"/>, so two quick choices are written in the order they were made.
/// A theme or waveform style is saved only once the saved one was restored: applying the saved one sends the same command as
/// choosing one. A backspin choice made before then counts, and wins over the saved value.</summary>
public sealed class SettingsRestorer(
    IPersistedChoice theme,
    IPersistedChoice waveformStyle,
    IPersistedChoice backspinTime,
    IPersistedChoice backspinDistance,
    IBackspinFeel backspinFeel,
    IEventPublisher publisher) : ISettingsRestorer
{
    private readonly IPersistedChoice _theme = theme;
    private readonly IPersistedChoice _waveformStyle = waveformStyle;
    private readonly IPersistedChoice _backspinTime = backspinTime;
    private readonly IPersistedChoice _backspinDistance = backspinDistance;
    private readonly IBackspinFeel _backspinFeel = backspinFeel;
    private readonly IEventPublisher _publisher = publisher;

    // True once the saved value was restored: from then on a choice is saved. App thread.
    private bool _themeRestored;
    private bool _waveformStyleRestored;

    public void Start()
    {
        _theme.Restore(saved =>
        {
            if (!string.IsNullOrEmpty(saved)) _publisher.Publish(new SavedThemeFound(saved));
            _themeRestored = true;
        });
        _waveformStyle.Restore(saved =>
        {
            if (!string.IsNullOrEmpty(saved)) _publisher.Publish(new SavedWaveformStyleFound(saved));
            _waveformStyleRestored = true;
        });
        _backspinFeel.TimeChosen += seconds => _backspinTime.Save(Text(seconds));
        _backspinFeel.DistanceChosen += beats => _backspinDistance.Save(Text(beats));
        _backspinTime.Restore(saved => { if (Number(saved) is { } seconds) _backspinFeel.RestoreSeconds(seconds); });
        _backspinDistance.Restore(saved => { if (Number(saved) is { } beats) _backspinFeel.RestoreBeats(beats); });
    }

    public void Handle(in ChooseTheme command)
    {
        if (_themeRestored) _theme.Save(command.Name);
    }

    public void Handle(in ChooseWaveformStyle command)
    {
        if (_waveformStyleRestored) _waveformStyle.Save(command.Id);
    }

    private string Text(double value) => value.ToString("R", CultureInfo.InvariantCulture);

    private double? Number(string? saved) =>
        double.TryParse(saved, NumberStyles.Float, CultureInfo.InvariantCulture, out var value) ? value : null;
}
