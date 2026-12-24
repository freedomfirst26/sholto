namespace Sholto.Host.Crash;

/// <summary>Writes one crash entry: for an unhandled exception as it happens, or for a crash found on the next start.</summary>
public interface ICrashLogWriter
{
    /// <summary>Appends an entry for <paramref name="exception"/>, raised by <paramref name="source"/>, and
    /// returns the full path of the file written. May throw on I/O failure; callers in a crash path catch.</summary>
    string Write(string source, Exception exception);

    /// <summary>Appends an entry for a crash of an earlier run, under the day it happened, and returns the full path of
    /// the file written. May throw on I/O failure.</summary>
    string Write(RecoveredCrash crash);
}
