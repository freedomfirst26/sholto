namespace Sholto.App.Performance;

/// <summary>The one calculation of how far apart two decks are on the BAR (downbeat to downbeat), shared by the phase meter and the magnet's centre-zone snap so they always agree.</summary>
public interface IBarPhaseError
{
    /// <summary>Signed beats that <paramref name="moving"/> must go forward to land on <paramref name="other"/>'s nearest downbeat phase: bar phase difference wrapped to within half a bar.</summary>
    double Beats(in BeatPosition moving, in BeatPosition other);

    /// <summary>Signed beats that <paramref name="moving"/> must go forward for its <see cref="Beats"/> to read
    /// <paramref name="heldBeats"/>, wrapped to within half a bar: both values wrap there, so their plain difference can
    /// be a whole bar out.</summary>
    double BeatsFromHeld(in BeatPosition moving, in BeatPosition other, double heldBeats);

    /// <summary><see cref="Beats"/> in milliseconds at <paramref name="bpm"/>.</summary>
    double Ms(in BeatPosition moving, in BeatPosition other, double bpm);
}
