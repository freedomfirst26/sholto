using Microsoft.Extensions.Options;
using Sholto.App.Audio;
using Sholto.App.Audio.BeatFx;
using Sholto.App.Decks;
using Sholto.Data;
using Sholto.Data.BeatFx;

namespace Sholto.App.BeatFx;

/// <summary>Holds the Beat FX unit's state and drives both decks' <c>beatfx</c> racks through the SetParam seam. Each change
/// sends the whole state to both racks (cheap, and the decks never drift apart) and publishes <see cref="BeatFxChanged"/>.
/// Before the audio engines attach, the racks ignore it (the seam's usual tolerance). App thread only.</summary>
public sealed class BeatFxUnit : IBeatFxUnit
{
    private const int DeckCount = 2;

    private readonly IDecks _decks;
    private readonly IEventPublisher _publisher;
    private readonly IReadOnlyList<BeatFxEntry> _entries;
    private readonly IBeatArrowFocus _focus;
    private readonly double _levelStep;
    private readonly double[] _beats;
    private int _index;
    private double _level;
    private bool _on;
    private BeatFxChannel _channel;

    public BeatFxUnit(IDecks decks, IEventPublisher publisher, IBeatFxCatalog catalog, IOptions<BeatFxOptions> options, IBeatArrowFocus focus)
    {
        _decks = decks;
        _publisher = publisher;
        _entries = catalog.Entries;
        _focus = focus;
        var o = options.Value;
        _levelStep = o.LevelStep;
        _beats = new double[_entries.Count];
        for (int i = 0; i < _beats.Length; i++) _beats[i] = _entries[i].DefaultBeats;
        _index = Math.Max(0, IndexOf(o.DefaultEffectId));
        _level = Math.Clamp(o.DefaultLevel, 0.0, 1.0);
        _channel = o.DefaultChannel;
    }

    public void Toggle() => Change(() => _on = !_on);

    public void StepSelect(int steps) => Change(() => _index = Wrap(_index + steps));

    public void SetLevel(double level)
    {
        if (double.IsNaN(level)) return;
        Change(() => _level = Math.Clamp(level, 0.0, 1.0));
    }

    public void NudgeLevel(int steps) => Change(() => _level = Math.Clamp(_level + steps * _levelStep, 0.0, 1.0));

    public void SetChannel(BeatFxChannel channel) => Change(() => _channel = channel);

    public void CycleChannel() => Change(() => _channel = _channel switch
    {
        BeatFxChannel.Deck1 => BeatFxChannel.Deck2,
        BeatFxChannel.Deck2 => BeatFxChannel.Both,
        _ => BeatFxChannel.Deck1,
    });

    public void StepBeats(int steps) => Change(() =>
    {
        var entry = _entries[_index];
        _beats[_index] = Math.Clamp(_beats[_index] * Math.Pow(2, steps), entry.MinBeats, entry.MaxBeats);
    });

    public void Announce()
    {
        Apply();
        Publish();
    }

    private void Change(Action mutate)
    {
        _focus.BeatFxTouched();
        mutate();
        Apply();
        Publish();
    }

    private void Apply()
    {
        for (int d = 0; d < DeckCount; d++)
        {
            var effects = _decks.DeckFor(d).Effects;
            effects.SetParam(BeatFxParamIds.EffectId, BeatFxParamIds.Select, _index);
            for (int i = 0; i < _beats.Length; i++)
                effects.SetParam(BeatFxParamIds.EffectId, BeatFxParamIds.BeatsBase + i, _beats[i]);
            effects.SetParam(BeatFxParamIds.EffectId, DeckEffect.MixParamId, _level);
            effects.SetParam(BeatFxParamIds.EffectId, BeatFxParamIds.Enabled, _on && Covers(d) ? 1.0 : 0.0);
        }
    }

    private bool Covers(int deck) => _channel switch
    {
        BeatFxChannel.Deck1 => deck == 0,
        BeatFxChannel.Deck2 => deck == 1,
        _ => true,
    };

    private void Publish()
    {
        var entry = _entries[_index];
        _publisher.Publish(new BeatFxChanged(entry.Id, entry.Name, _index, _entries.Count, _beats[_index], _level, _on, _channel));
    }

    private int Wrap(int index) => ((index % _entries.Count) + _entries.Count) % _entries.Count;

    private int IndexOf(string effectId)
    {
        for (int i = 0; i < _entries.Count; i++)
            if (_entries[i].Id == effectId) return i;
        return -1;
    }
}
