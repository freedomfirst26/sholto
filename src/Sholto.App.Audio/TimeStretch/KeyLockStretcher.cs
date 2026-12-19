using Microsoft.Extensions.Options;

namespace Sholto.App.Audio.TimeStretch;

/// <summary>
/// Random-access WSOLA (waveform-similarity overlap-add). Every hop (half a grain) it takes one grain of
/// <see cref="KeyLockOptions.WindowFrames"/> frames from the source, starting at a whole frame within
/// ±<see cref="KeyLockOptions.SearchFrames"/> of the rounded nominal playhead, chosen so that its first half
/// best matches what would naturally have followed the previous grain at 1x. The grains overlap-add under a
/// periodic Hann window, which sums to one at a half-window hop. The nominal playhead advances by exactly the
/// speed per output frame, so it never drifts from the vinyl path's; grains are copied at whole frames, so the
/// stretched path never interpolates.
/// </summary>
/// <remarks>
/// Audio-thread only: <see cref="Render"/> allocates nothing and takes no locks. Every buffer is sized from the
/// options in the constructor (explicit constructor for that reason).
/// </remarks>
public sealed class KeyLockStretcher : IKeyLockStretcher
{
    // Sentinel for "no previous grain" (fresh, or after Reset).
    private const long NoGrain = long.MinValue;

    // Sum of squares (mono L+R over one hop) below which the previous grain's continuation counts as
    // silence: nothing to line up with, so the grain is taken at the nominal playhead.
    private const double SilenceEnergy = 1e-9;

    // A candidate this quiet cannot be scored (division by ~0); it is skipped.
    private const double MinCandidateEnergy = 1e-12;

    private readonly int _windowFrames;
    private readonly int _hop;
    private readonly int _search;
    private readonly int _decimation;
    private readonly int _regionFrames;

    private readonly float[] _window;   // periodic Hann, W frames
    private readonly float[] _grain;    // W stereo frames read from the source
    private readonly float[] _tail;     // second half of the previous grain, windowed (H stereo frames)
    private readonly float[] _ring;     // the hop being played out (H stereo frames)
    private readonly float[] _scratch;  // stereo read of the search region
    private readonly float[] _mono;     // mono (L+R) of the search region
    private readonly float[] _reference; // mono (L+R) of the previous grain's natural continuation (H frames)

    private int _ringRead;
    private long _prevStart = NoGrain;

    public KeyLockStretcher(IOptions<KeyLockOptions> options)
    {
        var o = options.Value;
        if (o.WindowFrames < 4 || o.WindowFrames % 2 != 0)
            throw new ArgumentOutOfRangeException(nameof(options), o.WindowFrames, "WindowFrames must be even and at least 4.");
        if (o.SearchFrames < 0)
            throw new ArgumentOutOfRangeException(nameof(options), o.SearchFrames, "SearchFrames must not be negative.");
        if (o.CorrelationDecimation < 1 || o.CorrelationDecimation > o.WindowFrames / 2)
            throw new ArgumentOutOfRangeException(nameof(options), o.CorrelationDecimation,
                "CorrelationDecimation must be between 1 and half of WindowFrames.");

        _windowFrames = o.WindowFrames;
        _hop = _windowFrames / 2;
        _search = o.SearchFrames;
        _decimation = o.CorrelationDecimation;
        // Fine lags reach one coarse step past the search range either way, and each compares one hop.
        _regionFrames = 2 * _search + 2 * _decimation + _hop;

        _window = new float[_windowFrames];
        for (int n = 0; n < _windowFrames; n++)
            _window[n] = (float)(0.5 - 0.5 * Math.Cos(2 * Math.PI * n / _windowFrames));

        _grain = new float[_windowFrames * 2];
        _tail = new float[_hop * 2];
        _ring = new float[_hop * 2];
        _scratch = new float[Math.Max(_regionFrames, _hop) * 2];
        _mono = new float[_regionFrames];
        _reference = new float[_hop];
        _ringRead = _hop;
    }

    public void Reset()
    {
        _prevStart = NoGrain;
        _ringRead = _hop;
    }

    public int Render(IGrainSource source, Span<float> output, ref double positionFrames, float startSpeed, float endSpeed)
    {
        int frames = output.Length / 2;
        long end = source.FrameCount - 1;
        if (frames == 0 || positionFrames >= end) return 0;

        for (int i = 0; i < frames; i++)
        {
            if (_ringRead == _hop) ProduceHop(source, positionFrames);
            output[2 * i] = _ring[2 * _ringRead];
            output[2 * i + 1] = _ring[2 * _ringRead + 1];
            _ringRead++;

            // Same per-frame step as the providers' ramped reads.
            float step = startSpeed + (endSpeed - startSpeed) * ((i + 1) / (float)frames);
            positionFrames += step;
            if (positionFrames >= end) return i + 1;
        }
        return frames;
    }

    private void ProduceHop(IGrainSource source, double positionFrames)
    {
        long nominal = (long)Math.Round(positionFrames);
        long start = nominal;
        bool first = _prevStart == NoGrain;

        if (!first && LoadReference(source, _prevStart + _hop) >= SilenceEnergy)
            start = Search(source, nominal);

        source.ReadFrames(start, _grain);
        int h2 = _hop * 2;
        if (first)
        {
            // Nothing to overlap with: the first hop is the source itself, with no fade-in dip.
            _grain.AsSpan(0, h2).CopyTo(_ring);
        }
        else
        {
            for (int j = 0; j < _hop; j++)
            {
                float w = _window[j];
                _ring[2 * j] = _tail[2 * j] + _grain[2 * j] * w;
                _ring[2 * j + 1] = _tail[2 * j + 1] + _grain[2 * j + 1] * w;
            }
        }
        for (int j = 0; j < _hop; j++)
        {
            float w = _window[_hop + j];
            _tail[2 * j] = _grain[h2 + 2 * j] * w;
            _tail[2 * j + 1] = _grain[h2 + 2 * j + 1] * w;
        }

        _prevStart = start;
        _ringRead = 0;
    }

    /// <summary>Reads the previous grain's natural 1x continuation (one hop from <paramref name="target"/>) as
    /// mono into <see cref="_reference"/>; returns its energy.</summary>
    private double LoadReference(IGrainSource source, long target)
    {
        var stereo = _scratch.AsSpan(0, _hop * 2);
        source.ReadFrames(target, stereo);
        double energy = 0;
        for (int j = 0; j < _hop; j++)
        {
            float v = stereo[2 * j] + stereo[2 * j + 1];
            _reference[j] = v;
            energy += (double)v * v;
        }
        return energy;
    }

    /// <summary>The grain start within ±SearchFrames of <paramref name="nominal"/> whose first hop best matches
    /// <see cref="_reference"/> (normalised cross-correlation): a decimated coarse pass, then a full-rate pass
    /// one coarse step either side of its winner.</summary>
    private long Search(IGrainSource source, long nominal)
    {
        long regionStart = nominal - _search - _decimation;
        var stereo = _scratch.AsSpan(0, _regionFrames * 2);
        source.ReadFrames(regionStart, stereo);
        for (int t = 0; t < _regionFrames; t++)
            _mono[t] = stereo[2 * t] + stereo[2 * t + 1];

        int d = _decimation;
        int taps = _hop / d;
        int firstOffset = d;                    // region offset of lag nominal - SearchFrames
        int coarseCount = 2 * _search / d + 1;

        double energy = 0;
        for (int j = 0; j < taps; j++)
        {
            float v = _mono[firstOffset + j * d];
            energy += (double)v * v;
        }

        int coarseBest = -1;
        double bestScore = double.NegativeInfinity;
        for (int k = 0; k < coarseCount; k++)
        {
            int offset = firstOffset + k * d;
            if (k > 0)
            {
                // Slide the strided energy one coarse step: drop the frame that left, add the one that entered.
                float leaving = _mono[offset - d];
                float entering = _mono[offset + (taps - 1) * d];
                energy = Math.Max(0, energy + (double)entering * entering - (double)leaving * leaving);
            }
            if (energy < MinCandidateEnergy) continue;

            double cross = 0;
            for (int j = 0; j < taps; j++)
                cross += (double)_reference[j * d] * _mono[offset + j * d];
            double score = cross / Math.Sqrt(energy);
            if (score > bestScore)
            {
                bestScore = score;
                coarseBest = offset;
            }
        }
        if (coarseBest < 0) return nominal;

        int fineFrom = Math.Max(0, coarseBest - d);
        int fineTo = Math.Min(_regionFrames - _hop, coarseBest + d);
        int fineBest = coarseBest;
        bestScore = double.NegativeInfinity;
        for (int offset = fineFrom; offset <= fineTo; offset++)
        {
            double cross = 0, e = 0;
            for (int j = 0; j < _hop; j++)
            {
                float v = _mono[offset + j];
                cross += (double)_reference[j] * v;
                e += (double)v * v;
            }
            if (e < MinCandidateEnergy) continue;
            double score = cross / Math.Sqrt(e);
            if (score > bestScore)
            {
                bestScore = score;
                fineBest = offset;
            }
        }
        return regionStart + fineBest;
    }
}
