using System.Text;
using System.Threading.Channels;
using Sholto.Host.Crash;

namespace Sholto.Host.Logging;

/// <summary>Writes every log line to <c>sholto-&lt;yyyy-MM-dd&gt;.log</c> (UTC date) in the logs folder, beside the
/// crash logs, each line prefixed with its UTC time and the process that wrote it (two
/// running copies of Sholto share the file). <see cref="Append"/> only stamps the time and queues the line;
/// one background task drains the queue and appends to the file, flushing after each batch, so no caller (the audio
/// thread included) ever waits on disk. A line goes to the file of its own UTC date, so a session that runs past
/// midnight UTC rolls over to the next day's file. A disk error drops that batch and the writer carries on; the
/// console copy of the line is never affected. <see cref="Dispose"/> writes what is queued and closes the file.</summary>
public sealed class DailyLogFile : ILogLineSink, IDisposable
{
    private readonly string _folder;
    private readonly TimeProvider _time;
    private readonly IDailyLogNames _names;
    private readonly string _processMark;
    private readonly Channel<string> _queue;
    private readonly Task _writer;
    private string? _openName;
    private StreamWriter? _file;

    public DailyLogFile(ICrashLogLocator logsFolder, TimeProvider time, IDailyLogNames names, int processId)
    {
        _folder = logsFolder.LogsFolder;
        _time = time;
        _names = names;
        _processMark = " " + names.ProcessMark(processId) + " ";
        // Unbounded and multi-writer: TryWrite always succeeds without waiting, whoever calls it.
        _queue = Channel.CreateUnbounded<string>(new UnboundedChannelOptions { SingleReader = true });
        _writer = Task.Run(DrainAsync);
    }

    public void Append(string line)
    {
        var stamp = _names.Stamp(_time.GetUtcNow().UtcDateTime);
        _queue.Writer.TryWrite(stamp + _processMark + line);
    }

    public void Dispose()
    {
        _queue.Writer.TryComplete();
        // Bounded so a stuck disk cannot hold the app's exit.
        _writer.Wait(TimeSpan.FromSeconds(2));
    }

    private async Task DrainAsync()
    {
        var reader = _queue.Reader;
        while (await reader.WaitToReadAsync().ConfigureAwait(false))
        {
            try
            {
                while (reader.TryRead(out var line))
                    FileFor(line).WriteLine(line);
                _file?.Flush();
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException)
            {
                Close();
                while (reader.TryRead(out _)) { }
            }
        }
        Close();
    }

    // The line starts with its UTC date (yyyy-MM-dd), which names the file.
    private StreamWriter FileFor(string line)
    {
        var name = _names.FileNameFor(line);
        if (_file is not null && name == _openName)
            return _file;
        Close();
        Directory.CreateDirectory(_folder);
        var stream = new FileStream(Path.Combine(_folder, name), FileMode.Append, FileAccess.Write,
            FileShare.ReadWrite | FileShare.Delete);
        _file = new StreamWriter(stream, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
        _openName = name;
        return _file;
    }

    private void Close()
    {
        try { _file?.Dispose(); }
        catch (IOException) { }
        _file = null;
        _openName = null;
    }
}
