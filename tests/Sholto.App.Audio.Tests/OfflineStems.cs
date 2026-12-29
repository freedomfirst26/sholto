using Sholto.App.Analysis.Stems;
using Sholto.App.Audio.Playback;
using Sholto.TestSupport.Decks;

namespace Sholto.App.Audio.Tests;

/// <summary>One deck of the sound engine with no sound card, for hearing what a set of stems plays. The output is the
/// stems' own samples at their gains (see <see cref="OfflineEngine"/>).</summary>
internal sealed class OfflineStems : IDisposable
{
    private readonly OfflineEngine _engine = new();

    public OfflineStems()
    {
        _engine.Start();
        Playback = _engine.Create(0);
    }

    public IDeckPlayback Playback { get; }

    /// <summary>Puts <paramref name="stems"/> on the deck; <paramref name="prepare"/> sets them up first.</summary>
    public OfflineStems Load(StemSamples stems, Action<IPreparedStems>? prepare = null)
    {
        var prepared = Playback.PrepareStems(stems);
        prepare?.Invoke(prepared);
        Playback.SwitchToStems(prepared, stems);
        return this;
    }

    /// <summary>Plays on and answers the next <paramref name="samples"/> interleaved stereo samples.</summary>
    public float[] Play(int samples)
    {
        Playback.Play();
        return _engine.Render(samples / 2);
    }

    public void Dispose() => _engine.Dispose();
}
