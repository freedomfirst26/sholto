using Microsoft.Extensions.Options;

namespace Sholto.Interface.Controller.PlayLights;

/// <summary>Beat 1 of the bar lights IN, beat 2 OUT, beat 3 BEAT SYNC, any later beat nothing. In the countdown
/// all three flash together, once per beat, and twice per beat in the last bar.</summary>
public sealed class PlayLightPattern(IOptions<PlayLightChaseOptions> options) : IPlayLightPattern
{
    private readonly int _countdownBars = options.Value.CountdownBars;

    public ChaseLights At(double beat, int beatsPerBar, int boundaryBar)
    {
        var whole = (long)Math.Floor(beat);
        var barsLeft = boundaryBar < 0 ? double.PositiveInfinity : boundaryBar - beat / beatsPerBar;
        if (barsLeft > 0 && barsLeft <= _countdownBars)
        {
            var flashesPerBeat = barsLeft <= 1 ? 2 : 1;
            var phase = (beat - whole) * flashesPerBeat;
            var on = phase - Math.Floor(phase) < 0.5;
            return new ChaseLights(on, on, on, true);
        }
        var inBar = (int)((whole % beatsPerBar + beatsPerBar) % beatsPerBar);
        return new ChaseLights(inBar == 0, inBar == 1, inBar == 2, false);
    }
}
