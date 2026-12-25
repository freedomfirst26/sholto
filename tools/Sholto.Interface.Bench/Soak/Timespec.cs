using System.Runtime.InteropServices;

namespace Sholto.Interface.Bench.Soak;

/// <summary>The C library's <c>struct timespec</c> on 64-bit Linux.</summary>
[StructLayout(LayoutKind.Sequential)]
internal struct Timespec
{
    public long Seconds;
    public long Nanoseconds;
}
