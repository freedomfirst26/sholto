using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;
using Sholto.App.Analysis.Pooling;
using Sholto.App.Analysis.Scheduling;

namespace Sholto.App.Audio;

/// <summary>M4A/AAC, and the preferred decoder for MP3, WAV/AIFF and FLAC (the in-process
/// decoders stay as fallbacks — see <see cref="AudioDecoderFactory"/>), via an external ffmpeg process. No in-process decoder in the
/// current dependency set handles AAC on Linux: NAudio's AAC path needs
/// MediaFoundation (Windows-only), and SoundFlow/miniaudio has no AAC decoder either.
/// ffmpeg is already a required runtime dependency (installed by sholto-setup), so this shells out to it rather than pulling in a new library —
/// the same subprocess pattern stem worker uses.
/// ffmpeg decodes and resamples straight to the target format, so its stdout is
/// already 48 kHz stereo float32 with no further conversion needed.
///
/// Deliberately NOT run through <c>ExternalToolRunner</c>: this is a streaming
/// decoder whose stdout is consumed as a live pipe straight into the audio path. It
/// has no completed-postcondition shape, and buffering its output the way the runner
/// does for a batch tool would break decoding.</summary>
public sealed class FfmpegDecodeStrategy(
    string ffmpegPath,
    IBackgroundCommandFactory? background = null,
    IBatchRunContext? batch = null,
    IProcessConfiner? confiner = null) : IAudioDecodeStrategy
{
    // A decode inside a Track List analysis runs at idle priority. A decode for a track the DJ is loading does not:
    // they are waiting on it.
    private readonly IBackgroundCommandFactory? _background = background;
    private readonly IBatchRunContext? _batch = batch;
    // On Windows the batch decode is lowered after it starts; Linux's exec wrapper already lowered it.
    private readonly IProcessConfiner _confiner = confiner ?? new NoProcessConfiner();

    // Resolved once at bootstrap (App.axaml.cs, via ExternalToolFinder) and handed
    // in as a plain value — this class does no lookup of its own.
    private readonly string _ffmpegPath = ffmpegPath;

    public bool CanDecode(string extension) =>
        extension is ".m4a" or ".aac" or ".mp4" or ".mp3" or ".wav" or ".aiff" or ".aif" or ".flac";

    public float[] Decode(string filePath) => Run(filePath, stdout =>
    {
        using var buffer = new MemoryStream();
        stdout.CopyTo(buffer);
        byte[] bytes = buffer.GetBuffer();
        // Trim to a whole number of floats before reinterpreting.
        int floatCount = (int)buffer.Length / sizeof(float);
        return MemoryMarshal.Cast<byte, float>(bytes.AsSpan(0, floatCount * sizeof(float))).ToArray();
    }, release: _ => { });

    /// <summary>Reads ffmpeg's output straight into a pooled buffer: no MemoryStream doubling and no final copy, so once the
    /// pool holds arrays as long as the library's tracks a decode allocates nothing big at all.</summary>
    public PooledBuffer<float> DecodeInto(string filePath, IBufferPool<float> pool) => Run(filePath, stdout =>
    {
        var buffer = pool.Rent(0);
        buffer.SetLength(buffer.Capacity); // the whole array is ours to fill until the real length is known
        try
        {
            long filledBytes = 0;
            while (true)
            {
                var bytes = MemoryMarshal.AsBytes(buffer.Span);
                if (filledBytes == bytes.Length)
                {
                    var bigger = pool.Rent(Math.Max(buffer.Capacity + buffer.Capacity / 2, MinGrowFloats));
                    bigger.SetLength(bigger.Capacity);
                    buffer.Span.CopyTo(bigger.Span);
                    buffer.Release();
                    buffer = bigger;
                    bytes = MemoryMarshal.AsBytes(buffer.Span);
                }
                int read = stdout.Read(bytes[(int)filledBytes..]);
                if (read == 0) break;
                filledBytes += read;
            }
            // A whole number of floats; a stray trailing byte or three is dropped, as Decode does.
            buffer.SetLength((int)(filledBytes / sizeof(float)));
            return buffer;
        }
        catch
        {
            buffer.Release();
            throw;
        }
    }, release: buffer => buffer.Release());

    // The smallest step a pooled decode grows by: about ten seconds of 48 kHz stereo. Only matters before the pool holds a
    // track-sized array.
    private const int MinGrowFloats = 1 << 20;

    private T Run<T>(string filePath, Func<Stream, T> readStdout, Action<T> release)
    {
        string[] args =
        [
            "-v", "error", "-nostdin", "-i", filePath, "-vn", "-f", "f32le",
            "-ac", AudioFileDecoder.TargetChannels.ToString(),
            "-ar", AudioFileDecoder.TargetSampleRate.ToString(),
            "-",
        ];
        bool inBackground = _background is not null && _batch is { InBatch: true };
        IBackgroundCommandFactory commands = inBackground ? _background! : new DirectCommandFactory();
        var psi = commands.Create(_ffmpegPath, args);
        psi.RedirectStandardOutput = true;
        psi.RedirectStandardError = true;
        psi.UseShellExecute = false;

        Process proc;
        try
        {
            proc = Process.Start(psi)!;
        }
        catch (Win32Exception ex)
        {
            throw new InvalidOperationException(
                "ffmpeg was not found. Run ./sholto-setup in the Sholto folder, or install ffmpeg, and try again.", ex);
        }

        using (proc)
        using (inBackground ? _confiner.Confine(proc) : null)
        {
            // Read stderr on its own task so a chatty stderr pipe can't fill up and
            // deadlock against stdout while we're still reading it.
            var stderrTask = proc.StandardError.ReadToEndAsync();

            T result;
            using (var stdout = proc.StandardOutput.BaseStream)
                result = readStdout(stdout);

            string stderr = stderrTask.GetAwaiter().GetResult();
            proc.WaitForExit();

            if (proc.ExitCode != 0)
            {
                release(result);
                throw new InvalidOperationException(
                    $"ffmpeg failed to decode '{filePath}' (exit {proc.ExitCode}): {stderr}");
            }

            return result;
        }
    }
}
