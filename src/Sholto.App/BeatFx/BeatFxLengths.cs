using Sholto.App.Decks;
using Sholto.Data.BeatFx;
using Sholto.Data.Effects;
using Sholto.Data.Messaging;

namespace Sholto.App.BeatFx;

/// <summary>Keeps each deck's selected beat effect and the length of each, drives the effect's Beats parameter through
/// the generic SetParam seam and publishes <see cref="BeatFxLengthChanged"/>. Range comes from the effect's own
/// parameter metadata, so halving and doubling stop at what the effect supports. Selecting a pad effect hands the BEAT
/// arrows back to the pads (<see cref="IBeatArrowFocus"/>).</summary>
public sealed class BeatFxLengths(IDecks decks, IEventPublisher publisher, IBeatArrowFocus focus) : IBeatFxLengths
{
    /// <summary>The Beats parameter id every beat effect shares (echo, roll, trans).</summary>
    private const int BeatsParamId = 1;
    private const string DefaultEffect = DeckEffectIds.Roll;

    private readonly IDecks _decks = decks;
    private readonly IEventPublisher _publisher = publisher;
    private readonly IBeatArrowFocus _focus = focus;
    private readonly string[] _selected = [DefaultEffect, DefaultEffect];
    private readonly Dictionary<(int Deck, string Effect), double> _beats = [];
    private int _lastDeck;

    public void Select(int deck, string effectId)
    {
        if ((uint)deck > 1u) return;
        _focus.PadFxTouched();
        _selected[deck] = effectId;
        _lastDeck = deck;
        if (TryParam(deck, effectId, out var param)) Publish(deck, effectId, Current(deck, effectId, param));
    }

    public void Step(int deck, int steps)
    {
        if (steps == 0) return;
        if (deck < 0) deck = _lastDeck;
        if ((uint)deck > 1u) return;
        var effectId = _selected[deck];
        if (!TryParam(deck, effectId, out var param)) return;

        var next = Math.Clamp(Current(deck, effectId, param) * Math.Pow(2, steps), param.Min, param.Max);
        _beats[(deck, effectId)] = next;
        _decks.DeckFor(deck).Effects.SetParam(effectId, BeatsParamId, next);
        Publish(deck, effectId, next);
    }

    private double Current(int deck, string effectId, EffectParamRange param) =>
        _beats.TryGetValue((deck, effectId), out var beats) ? beats : param.Default;

    private bool TryParam(int deck, string effectId, out EffectParamRange range)
    {
        foreach (var effect in _decks.DeckFor(deck).Effects.Effects)
        {
            if (effect.EffectId != effectId) continue;
            foreach (var p in effect.Params)
            {
                if (p.Id != BeatsParamId) continue;
                range = new EffectParamRange(p.Min, p.Max, p.Default);
                return true;
            }
        }
        range = default;
        return false;
    }

    private void Publish(int deck, string effectId, double beats) =>
        _publisher.Publish(new BeatFxLengthChanged(deck, effectId, beats));

    private readonly record struct EffectParamRange(double Min, double Max, double Default);
}
