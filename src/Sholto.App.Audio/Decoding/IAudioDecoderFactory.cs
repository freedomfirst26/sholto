namespace Sholto.App.Audio.Decoding;

/// <summary>Builds the decoder lineup: which strategy decodes which extension, in what order.</summary>
public interface IAudioDecoderFactory
{
    /// <summary>The lineup over the given strategies, ffmpeg preferred.</summary>
    IAudioFileDecoder Create(IAudioDecodeStrategy ffmpeg, IAudioDecodeStrategy flac, INAudioDecoding naudio);
}
