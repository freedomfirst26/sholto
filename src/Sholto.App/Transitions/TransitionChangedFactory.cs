using Microsoft.Extensions.Options;
using Sholto.Data.Transitions;

namespace Sholto.App.Transitions;

public sealed class TransitionChangedFactory(IDeckBars bars, ITransitionAutomation automation, IOptions<TransitionOptions> options)
    : ITransitionChangedFactory
{
    private const int NoDeck = -1;

    // The blink is lit for this share of its period.
    private const double FlashDuty = 0.5;

    private readonly IDeckBars _bars = bars;
    private readonly ITransitionAutomation _automation = automation;
    private readonly double _barReadToleranceBars = options.Value.BarReadToleranceBars;
    private readonly double _armedBlinkBeats = options.Value.ArmedBlinkBeats;
    private readonly double _preRollBlinkBeats = options.Value.PreRollBlinkBeats;

    public TransitionChanged CreateIdle() =>
        new(TransitionStage.Idle, NoDeck, NoDeck, 0, 0, 0, 0, 0, false, TransitionRefusal.None);

    public TransitionChanged CreateRefused(int toDeck, TransitionRefusal why) =>
        new(TransitionStage.Refused, 1 - toDeck, toDeck, 0, 0, 0, 0, 0, false, why);

    public TransitionChanged Create(TransitionStage stage, TransitionPlan plan)
    {
        int length = 0;
        int barsToGo = 0, beatsToGo = 0;
        bool flash = false;
        if (stage is TransitionStage.Armed or TransitionStage.PreRoll or TransitionStage.Running)
        {
            length = _automation.LengthBars;
            double barA = _bars.Bar(plan.FromDeck);
            int beatsPerBar = Math.Max(1, _bars.BeatsPerBar(plan.FromDeck));
            double left = stage == TransitionStage.Running ? length - (barA - plan.FromBar) : plan.FromBar - barA;
            barsToGo = Math.Max(0, (int)Math.Ceiling(left - _barReadToleranceBars));
            if (barsToGo == 1) beatsToGo = Math.Max(0, (int)Math.Ceiling(left * beatsPerBar - _barReadToleranceBars));
            if (stage != TransitionStage.Running)
                flash = FlashOn(barA * beatsPerBar, stage == TransitionStage.Armed ? _armedBlinkBeats : _preRollBlinkBeats);
        }
        return new TransitionChanged(stage, plan.FromDeck, plan.ToDeck, plan.FromBar, plan.ToBar, length,
            barsToGo, beatsToGo, flash, TransitionRefusal.None);
    }

    /// <summary>Lit for the first half of every <paramref name="periodBeats"/>, on the outgoing deck's beat, so
    /// the blink keeps time with the music.</summary>
    private bool FlashOn(double beat, double periodBeats)
    {
        if (periodBeats <= 0) return true;
        double phase = beat / periodBeats;
        return phase - Math.Floor(phase) < FlashDuty;
    }
}
