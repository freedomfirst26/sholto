using Sholto.App.Audio.Tempo;

namespace Sholto.App.Audio.Native;

/// <summary>
/// The C interface has one effect tempo for all synced effects, but the deck's mixer keeps a ringing echo at the tempo
/// it had (<c>includeEcho: false</c>). The echo's delay is beats x 60 / bpm, so it can be held by sending it a length in
/// beats that gives, at the new tempo, the delay the chosen length gave at the held one.
/// </summary>
internal sealed class EchoTempoHold(ITempoMath tempoMath)
{
    private const double CapacitySeconds = 4.0;
    private const int MostNudges = 64;

    private readonly ITempoMath _tempoMath = tempoMath;

    /// <param name="beats">The length the DJ chose.</param>
    /// <param name="heldBpm">The tempo the echo is to keep.</param>
    /// <param name="sentBpm">The tempo the engine is given.</param>
    public double Beats(double beats, double heldBpm, double sentBpm, int sampleRate)
    {
        if (heldBpm == sentBpm || double.IsNaN(beats)) return beats;
        int capacity = (int)(sampleRate * CapacitySeconds);
        int wanted = _tempoMath.BeatsToSamples(beats, heldBpm, sampleRate, capacity);
        double held = beats * sentBpm / heldBpm;
        for (int i = 0; i < MostNudges; i++)
        {
            int got = _tempoMath.BeatsToSamples(held, sentBpm, sampleRate, capacity);
            if (got == wanted) break;
            held = got < wanted ? Math.BitIncrement(held) : Math.BitDecrement(held);
        }
        return held;
    }
}
