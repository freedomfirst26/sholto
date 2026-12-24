using System.Runtime.InteropServices;

namespace Sholto.App.Audio.Tests.Signals;

/// <summary>Runs work on a thread set up like the live audio thread: miniaudio makes it treat denormals as zero
/// (MXCSR flush-to-zero and denormals-are-zero), which .NET threads otherwise never do.</summary>
public sealed class DenormalsAsZeroThread
{
    private const uint FlushToZeroAndDenormalsAreZero = 0x8040;
    private const int EnvironmentBytes = 32;   // glibc x86-64 fenv_t: the 28-byte x87 state, then MXCSR
    private const int MxcsrOffset = 28;

    /// <summary>True where the mode can be set: 64-bit x86 Linux.</summary>
    public bool IsSupported => OperatingSystem.IsLinux() && RuntimeInformation.ProcessArchitecture == Architecture.X64;

    public void Run(Action work)
    {
        Exception? failure = null;
        var thread = new Thread(() =>
        {
            try
            {
                var environment = new byte[EnvironmentBytes];
                if (fegetenv(environment) != 0) throw new InvalidOperationException("fegetenv failed");
                var mxcsr = BitConverter.ToUInt32(environment, MxcsrOffset) | FlushToZeroAndDenormalsAreZero;
                BitConverter.TryWriteBytes(environment.AsSpan(MxcsrOffset), mxcsr);
                if (fesetenv(environment) != 0) throw new InvalidOperationException("fesetenv failed");
                work();
            }
            catch (Exception e)
            {
                failure = e;
            }
        });
        thread.Start();
        thread.Join();
        if (failure is not null) throw new InvalidOperationException("the work on the audio-like thread failed", failure);
    }

    // Statics forced by P/Invoke.
    [DllImport("libm.so.6")] private static extern int fegetenv(byte[] environment);
    [DllImport("libm.so.6")] private static extern int fesetenv(byte[] environment);
}
