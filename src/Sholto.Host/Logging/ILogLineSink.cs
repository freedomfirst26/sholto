namespace Sholto.Host.Logging;

/// <summary>Somewhere a finished log line (<c>[Tag] message</c>) is kept besides the console. <see cref="Append"/>
/// never blocks on disk: any thread may call it, the audio callback included.</summary>
public interface ILogLineSink
{
    void Append(string line);
}
