using Sholto.App.Audio.Effects;
using Sholto.Data.Messaging;
using Sholto.Data.PadEffects;

namespace Sholto.App.Decks;

public sealed class DeckHeldEffects(int index, IDeckEffects effects, IEventPublisher publisher) : IDeckHeldEffects
{
    private const string RollEffectId = "roll";
    private const string CrushEffectId = "crush";
    private const string TransEffectId = "trans";
    private const int EnableParamId = 0;

    private readonly int _index = index;
    private readonly IDeckEffects _effects = effects;
    private readonly IEventPublisher _publisher = publisher;
    private readonly string[] _padEffectIds = [PadEffectIds.Reverb, PadEffectIds.Flanger, PadEffectIds.FilterSweep];
    private readonly HashSet<string> _padEffects = [];
    private bool _rollActive;
    private bool _crushActive;
    private bool _transActive;

    public event Action<DeckChange>? Changed;

    public bool RollActive
    {
        get => _rollActive;
        set
        {
            Enable(RollEffectId, value);
            _rollActive = value;
            PublishRoll();
        }
    }

    public bool CrushActive
    {
        get => _crushActive;
        set
        {
            Enable(CrushEffectId, value);
            _crushActive = value;
            PublishCrush();
        }
    }

    public bool TransActive
    {
        get => _transActive;
        set
        {
            Enable(TransEffectId, value);
            _transActive = value;
            PublishTrans();
        }
    }

    public bool EchoActive
    {
        get => _effects.EchoActive;
        set
        {
            _effects.SetEcho(value);
            Changed?.Invoke(DeckChange.Echo);
            PublishEcho();
        }
    }

    public bool IsPadEffectActive(string effectId) => _padEffects.Contains(effectId);

    public void SetPadEffectActive(string effectId, bool on)
    {
        if (Array.IndexOf(_padEffectIds, effectId) < 0) return;
        Enable(effectId, on);
        if (on) _padEffects.Add(effectId); else _padEffects.Remove(effectId);
        PublishPadEffect(effectId);
    }

    public void PublishCurrent()
    {
        PublishEcho();
        PublishRoll();
        PublishCrush();
        PublishTrans();
        foreach (var id in _padEffectIds) PublishPadEffect(id);
    }

    public void ResetForNewTrack()
    {
        _rollActive = false;
        _crushActive = false;
        _transActive = false;
        _padEffects.Clear();
        PublishCurrent();
    }

    private void Enable(string effectId, bool on) => _effects.SetParam(effectId, EnableParamId, on ? 1 : 0);

    private void PublishEcho() => _publisher.Publish(new EchoChanged(_index, _effects.EchoActive));

    private void PublishRoll() => _publisher.Publish(new RollChanged(_index, _rollActive));

    private void PublishCrush() => _publisher.Publish(new CrushChanged(_index, _crushActive));

    private void PublishTrans() => _publisher.Publish(new TransChanged(_index, _transActive));

    private void PublishPadEffect(string effectId) =>
        _publisher.Publish(new PadEffectChanged(_index, effectId, _padEffects.Contains(effectId)));
}
