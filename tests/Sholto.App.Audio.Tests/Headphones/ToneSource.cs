using SoundFlow.Abstracts;
using SoundFlow.Structs;
using Sholto.App.Audio.Mixing;
using SfEngine = SoundFlow.Abstracts.AudioEngine;

namespace Sholto.App.Audio.Tests.Headphones;

/// <summary>A mix source playing one steady sine (both channels), with a fixed master gain and cue flag.</summary>
internal sealed class ToneSource : SoundComponent, IMixSource
{
    private readonly double _step;
    private readonly float _amplitude;
    private long _sample;

    public ToneSource(SfEngine engine, AudioFormat format, double frequency, float amplitude, float masterGain, bool cueActive)
        : base(engine, format)
    {
        _step = 2 * Math.PI * frequency / format.SampleRate;
        _amplitude = amplitude;
        MasterGain = masterGain;
        CueActive = cueActive;
        this.UseUnityGain(); // the component's pan law would otherwise halve the stereo
    }

    public override string Name { get; set; } = "ToneSource";

    public SoundComponent Component => this;

    public bool CueActive { get; }

    public float MasterGain { get; }

    protected override void GenerateAudio(Span<float> buffer, int channels)
    {
        for (int i = 0; i < buffer.Length; i += channels)
        {
            float s = (float)(_amplitude * Math.Sin(_step * _sample++));
            for (int c = 0; c < channels; c++) buffer[i + c] = s;
        }
    }
}
