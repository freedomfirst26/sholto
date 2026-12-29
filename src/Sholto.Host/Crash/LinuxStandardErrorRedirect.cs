using System.Runtime.InteropServices;

namespace Sholto.Host.Crash;

/// <summary>See <see cref="IStandardErrorRedirect"/>: <c>dup2</c> of the file onto descriptor 2. The kernel then writes
/// straight to the file, so text printed while the process is dying needs nothing of ours to be still running.
/// The file is opened with <c>open</c> rather than a <see cref="FileStream"/>: .NET locks what it opens, and programs
/// Sholto starts inherit descriptor 2, so they would hold that lock after Sholto is gone.</summary>
public sealed class LinuxStandardErrorRedirect : IStandardErrorRedirect
{
    private const int StandardError = 2;
    private const string StandardErrorLink = "/proc/self/fd/2";
    private const int WriteOnly = 0x1;
    private const int Append = 0x400;

    public string? CurrentTarget()
    {
        try { return new FileInfo(StandardErrorLink).LinkTarget; }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { return null; }
    }

    public bool AppendTo(string path)
    {
        var file = Native.open(path, WriteOnly | Append);
        if (file < 0)
            return false;
        // Descriptor 2 was closed at start and open() has just taken it: nothing left to do, and closing would undo it.
        if (file == StandardError)
            return true;
        var done = Native.dup2(file, StandardError) == StandardError;
        _ = Native.close(file);
        return done;
    }

    /// <summary>FORCED STATIC: P/Invoke externs must be static members; this nested type holds nothing else.</summary>
    private static class Native
    {
        [DllImport("libc", EntryPoint = "open")]
        public static extern int open([MarshalAs(UnmanagedType.LPUTF8Str)] string path, int flags);

        [DllImport("libc", EntryPoint = "dup2")]
        public static extern int dup2(int from, int to);

        [DllImport("libc", EntryPoint = "close")]
        public static extern int close(int file);
    }
}
