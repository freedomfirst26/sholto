using Sholto.App.Audio.Effects;
using Sholto.Data.Effects;
using Sholto.Data.Messaging;
using Sholto.Data.Mixer;

namespace Sholto.App.Decks;

/// <inheritdoc cref="IDeckChannel"/>
public sealed class DeckChannel(int index, IDeckEffects effects, IEventPublisher publisher) : IDeckChannel
{
    private const int LowBand = 0;
    private const int MidBand = 1;
    private const int HighBand = 2;

    // EQ flat, filter off: what the audio starts at and what a load resets it to.
    private const double Centre = 0.5;

    private readonly IDeckEffects _effects = effects;
    private readonly IEventPublisher _publisher = publisher;
    private DeckChannelChanged _now = new(index, Centre, Centre, Centre, Centre, DeckEffectIds.TrimDefaultPosition);

    public void SetEq(int band, double value)
    {
        if (band is not (LowBand or MidBand or HighBand)) return;
        double position = Math.Clamp(value, 0.0, 1.0);
        _effects.SetEq(band, position);
        Change(band switch
        {
            LowBand => _now with { Low = position },
            MidBand => _now with { Mid = position },
            _ => _now with { High = position },
        });
    }

    public void SetFilter(double position)
    {
        double clamped = Math.Clamp(position, 0.0, 1.0);
        _effects.SetFilter(clamped);
        Change(_now with { Filter = clamped });
    }

    public void SetTrim(double position)
    {
        double clamped = Math.Clamp(position, 0.0, 1.0);
        SendTrim(clamped);
        Change(_now with { Trim = clamped });
    }

    public void ResetForNewTrack() => Change(_now with { Low = Centre, Mid = Centre, High = Centre, Filter = Centre });

    public void Reapply()
    {
        _effects.SetEq(LowBand, _now.Low);
        _effects.SetEq(MidBand, _now.Mid);
        _effects.SetEq(HighBand, _now.High);
        _effects.SetFilter(_now.Filter);
        SendTrim(_now.Trim);
    }

    public void PublishCurrent() => _publisher.Publish(_now);

    private void SendTrim(double position) =>
        _effects.SetParam(DeckEffectIds.Trim, DeckEffectIds.TrimPositionParam, position);

    private void Change(DeckChannelChanged next)
    {
        if (next == _now) return;
        _now = next;
        _publisher.Publish(next);
    }
}
