using SoundFlow.Abstracts;
using SoundFlow.Structs;
using SfEngine = SoundFlow.Abstracts.AudioEngine;

namespace Sholto.Interface.Bench.Channels;

/// <summary>A SoundFlow source that plays its <see cref="IToneFrameWriter"/>'s tone on one device channel.</summary>
/// <param name="engine">The engine the device belongs to.</param>
/// <param name="format">The device format the component renders.</param>
/// <param name="writer">Writes the tone into each device buffer.</param>
public sealed class SingleChannelTone(SfEngine engine, AudioFormat format, IToneFrameWriter writer) : SoundComponent(engine, format)
{
    private readonly IToneFrameWriter _writer = writer;

    public override string Name { get; set; } = "SingleChannelTone";

    protected override void GenerateAudio(Span<float> buffer, int channels) => _writer.Write(buffer, channels);
}
