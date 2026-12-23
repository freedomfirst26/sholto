using Sholto.Interface.Controller.Midi;
using Sholto.Interface.Controller.Model;

namespace Sholto.Interface.Bench.Scratch;

public sealed class HandScriptFactory : IHandScriptFactory
{
    // The FLX4 jog CC is centred on 64: one message carries at most 63 ticks either way.
    private const int MaxDeltaPerMessage = 63;

    // Fixed seed: a jittered run is the same every time.
    private const int JitterSeed = 20261221;

    /// <summary>The hand's whole script, in time order: touch at the start of the wind, a jog message every
    /// interval while the hand is on (ticks carried so the average speed is exact), lift and re-grip on the case's
    /// rhythm, lift at the end.</summary>
    public IReadOnlyList<HandEvent> Create(ScratchProbeCase wind, double leadMs, double windEndMs, double liftMs, double ticksPerMs)
    {
        var jitter = new Random(JitterSeed);
        var events = new List<HandEvent>();
        bool regrips = wind.RegripEveryMs > 0 && wind.RegripGapMs > 0;
        double strokeStart = leadMs;
        double carry = 0;
        while (strokeStart < windEndMs)
        {
            double strokeEnd = regrips ? Math.Min(strokeStart + wind.RegripEveryMs, windEndMs) : windEndMs;
            if (!wind.SideRing) events.Add(new HandEvent(strokeStart, new ControllerEvent.JogTouch(0, true)));
            if (!wind.SideRing && wind.FlickerEveryMs > 0 && wind.FlickerMs > 0)
            {
                for (double f = strokeStart + wind.FlickerEveryMs; f + wind.FlickerMs < strokeEnd; f += wind.FlickerEveryMs)
                {
                    events.Add(new HandEvent(f, new ControllerEvent.JogTouch(0, false)));
                    events.Add(new HandEvent(f + wind.FlickerMs, new ControllerEvent.JogTouch(0, true)));
                }
            }
            for (double t = strokeStart + wind.MessageIntervalMs; t < strokeEnd; t += wind.MessageIntervalMs)
            {
                carry += ticksPerMs * wind.MessageIntervalMs;
                int delta = Math.Clamp((int)Math.Truncate(carry), -MaxDeltaPerMessage, MaxDeltaPerMessage);
                carry -= delta;
                double late = wind.JitterMs > 0 ? jitter.NextDouble() * wind.JitterMs : 0;
                // The FLX4 reports a turn on the edge CC whenever the top is not being touched.
                var source = wind.SideRing || InFlicker(wind, strokeStart, t) ? JogSource.SideRing : JogSource.TopPlatter;
                if (delta != 0) events.Add(new HandEvent(Math.Min(t + late, strokeEnd - 1e-6), new ControllerEvent.JogRotated(0, delta, source)));
            }
            // The last stroke lifts after the hold (the hand rests on the stopped platter till then).
            double lift = strokeEnd >= windEndMs ? liftMs : strokeEnd;
            if (!wind.SideRing) events.Add(new HandEvent(lift, new ControllerEvent.JogTouch(0, false)));
            strokeStart = strokeEnd + (regrips ? wind.RegripGapMs : 0);
            if (!regrips) break;
        }
        // Late delivery bunches messages (their sum is unchanged); a stable sort keeps the touch edges in place.
        return events.OrderBy(e => e.AtMs).ToList();
    }

    private bool InFlicker(ScratchProbeCase wind, double strokeStart, double t)
    {
        if (wind.FlickerEveryMs <= 0 || wind.FlickerMs <= 0) return false;
        double into = (t - strokeStart) % wind.FlickerEveryMs;
        return t - strokeStart >= wind.FlickerEveryMs && into < wind.FlickerMs;
    }
}
