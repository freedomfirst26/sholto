using Sholto.App.Audio.Mixing;
using Sholto.App.Audio.Playback;
using Sholto.App.Dsp;

namespace Sholto.App.Mixer;

/// <summary>Forwards MASTER CUE and the headphones MIX knob to the audio engine once there is one. The engine starts after the
/// device picker, so <see cref="Engine"/> is assigned later (<see cref="Attach"/>); until then the MASTER CUE switch and
/// the last knob position are kept, and both are handed over on attach. The knob's blend uses
/// <paramref name="curve"/>, the crossfader's own curve, whose ends are exact (1, 0) and (0, 1).</summary>
public sealed class MasterCueOutput(ICrossfadeCurve curve) : IMasterCueOutput, IMasterCueEngineSink
{
    private readonly ICrossfadeCurve _curve = curve;
    private bool _masterCue;
    private HeadphoneMixGains? _headphoneMix;

    public ILiveAudioEngine? Engine { get; set; }

    public void Attach(ILiveAudioEngine engine)
    {
        Engine = engine;
        if (_masterCue) engine.SetMasterCue(true);
        if (_headphoneMix is not null) engine.SetHeadphoneMix(_headphoneMix);
    }

    public void SetMasterCue(bool on)
    {
        _masterCue = on;
        Engine?.SetMasterCue(on);
    }

    public void SetHeadphoneMix(double position)
    {
        _curve.ComputeGains(Math.Clamp(position, 0.0, 1.0), out float cue, out float master);
        _headphoneMix = new HeadphoneMixGains(cue, master);
        Engine?.SetHeadphoneMix(_headphoneMix);
    }
}
