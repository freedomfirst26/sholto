using Sholto.App.Audio.Decoding;

namespace Sholto.App.Audio.Tests.StemMixture;

public class AudioDecoderFactoryTests
{
    private static readonly HashSet<string> FfmpegExtensions =
        [".mp3", ".wav", ".aiff", ".aif", ".flac", ".m4a", ".aac", ".mp4"];

    [Theory]
    [InlineData("a.wav")]
    [InlineData("a.WAV")]
    [InlineData("a.aiff")]
    [InlineData("a.aif")]
    [InlineData("a.flac")]
    [InlineData("a.mp3")]
    [InlineData("a.m4a")]
    public void Ffmpeg_decodes_first(string file)
    {
        var ffmpeg = new DecodeStub(1f, FfmpegExtensions);
        var flac = new DecodeStub(2f, new HashSet<string> { ".flac" });
        var decoder = new AudioDecoderFactory().Create(ffmpeg, flac, new NAudioDecoding());

        Assert.Equal(1f, decoder.Decode("/x/" + file)[0]);
        Assert.Equal(0, flac.Calls);
    }

    [Fact]
    public void Flac_falls_back_to_miniaudio_when_ffmpeg_fails()
    {
        var ffmpeg = new DecodeStub(1f, FfmpegExtensions, fails: true);
        var flac = new DecodeStub(2f, new HashSet<string> { ".flac" });
        var decoder = new AudioDecoderFactory().Create(ffmpeg, flac, new NAudioDecoding());

        Assert.Equal(2f, decoder.Decode("/x/a.flac")[0]);
        Assert.Equal(1, ffmpeg.Calls);
    }

    [Fact]
    public void Wav_falls_back_to_naudio_when_ffmpeg_is_missing()
    {
        string wav = Path.Combine(Path.GetTempPath(), $"sholto-fallback-{Guid.NewGuid():N}.wav");
        try
        {
            new FloatWavFile().Write(wav, new float[2 * 4800], AudioFileDecoder.TargetSampleRate);
            var ffmpeg = new FfmpegDecodeStrategy("/nonexistent/ffmpeg-xyz");
            var decoder = new AudioDecoderFactory().Create(ffmpeg, new DecodeStub(2f, new HashSet<string>()), new NAudioDecoding());
            float[] pcm = decoder.Decode(wav);
            Assert.InRange(pcm.Length, 2 * 4700, 2 * 4900);
        }
        finally
        {
            File.Delete(wav);
        }
    }
}
