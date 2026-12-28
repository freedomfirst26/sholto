using Sholto.App.Audio.Decoding;
using SoundFlow.Enums;
using SoundFlow.Structs;

namespace Sholto.App.Audio.Playback;

/// <summary>The one deck format (48 kHz stereo F32): FLAC decodes straight to it, and <see cref="AudioEngine"/> attaches
/// every deck with it. Holds the SoundFlow type so the composition root need not name it.</summary>
public sealed class SoundFlowDeckFormat
{
    public AudioFormat Value { get; } = new()
    {
        SampleRate = AudioFileDecoder.TargetSampleRate,
        Channels = 2,
        Format = SampleFormat.F32,
    };
}
