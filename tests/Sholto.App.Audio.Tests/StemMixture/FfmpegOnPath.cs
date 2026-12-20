using System.Diagnostics;

namespace Sholto.App.Audio.Tests.StemMixture;

/// <summary>Whether an <c>ffmpeg</c> on PATH runs. Tests that need the real decoder skip without it, like
/// <see cref="FfmpegDecodeStrategyTests"/>.</summary>
internal sealed class FfmpegOnPath
{
    public bool Available()
    {
        try
        {
            using var proc = Process.Start(new ProcessStartInfo
            {
                FileName = "ffmpeg",
                ArgumentList = { "-version" },
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
            });
            proc!.WaitForExit(5000);
            return proc.ExitCode == 0;
        }
        catch
        {
            return false;
        }
    }
}
