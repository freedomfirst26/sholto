using Sholto.App.Audio.Playback;

namespace Sholto.App.Audio.Tests;

/// <summary>Prepared stems that note what they were told, in the playback's own list so the order shows.</summary>
internal sealed class RecordingPreparedStems(List<string> calls) : IPreparedStems
{
    private readonly List<string> _calls = calls;

    public void SetSpeed(float speed) => _calls.Add(FormattableString.Invariant($"stems speed {speed:0.###}"));
    public void SetKeyLock(bool on) => _calls.Add($"stems keyLock {on}");
    public void SetGain(int stem, float gain) => _calls.Add(FormattableString.Invariant($"stems gain {stem} {gain:0.###}"));
    public void Dispose() => _calls.Add("stems disposed");
}
