using System.Globalization;
using System.IO.Compression;
using System.Text;
using Microsoft.Extensions.Options;

namespace Sholto.App.ProblemReports;

/// <summary>See <see cref="IProblemReportWriter"/>: <c>sholto-problem-report-&lt;local time&gt;.zip</c> with
/// <c>summary.txt</c> and the logs under <c>logs/</c>. Every line goes through the personal details filter. The zip gets
/// its name only once it is complete, so there is never half a report to attach.</summary>
public sealed class ProblemReportWriter(IProblemReportFiles files, ISystemSummary summary, IPersonalDetailsFilter filter,
    IReportFolders folders, TimeProvider time, IOptions<ProblemReportOptions> options) : IProblemReportWriter
{
    private const string UnfinishedExtension = ".part";
    private const long BytesPerMegabyte = 1024 * 1024;

    private readonly IProblemReportFiles _files = files;
    private readonly ISystemSummary _summary = summary;
    private readonly IPersonalDetailsFilter _filter = filter;
    private readonly IReportFolders _folders = folders;
    private readonly TimeProvider _time = time;
    private readonly long _maxLogBytes = options.Value.MaxLogMegabytes * BytesPerMegabyte;
    private readonly Encoding _utf8 = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false);

    public string Write()
    {
        Exception? refused = null;
        var name = $"sholto-problem-report-{_time.GetLocalNow().ToString("yyyy-MM-dd-HHmmss", CultureInfo.InvariantCulture)}.zip";
        foreach (var folder in _folders.InOrder())
        {
            try { return WriteTo(Path.Combine(folder, name)); }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException) { refused = e; }
        }
        throw new IOException(refused?.Message ?? "there is no folder to save it in", refused);
    }

    private string WriteTo(string path)
    {
        var unfinished = path + UnfinishedExtension;
        try
        {
            using (var zip = new ZipArchive(new FileStream(unfinished, FileMode.Create, FileAccess.Write, FileShare.None), ZipArchiveMode.Create))
            {
                AddSummary(zip);
                foreach (var file in _files.Pick())
                    AddLog(zip, file);
            }
            File.Move(unfinished, path, overwrite: true);
            return path;
        }
        catch
        {
            File.Delete(unfinished);
            throw;
        }
    }

    private void AddSummary(ZipArchive zip)
    {
        using var entry = Entry(zip, "summary.txt");
        entry.WriteLine($"Problem report saved {_time.GetUtcNow().UtcDateTime.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture)} UTC");
        foreach (var line in _summary.Lines())
            entry.WriteLine(_filter.Clean(line));
    }

    private void AddLog(ZipArchive zip, string path)
    {
        FileStream file;
        // The logs of the running Sholto are open and still being written to.
        try { file = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete); }
        // Deleted by the daily clean-up meanwhile, or not ours to read: the rest is still worth having.
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { return; }

        using var log = file;
        using var entry = Entry(zip, "logs/" + Path.GetFileName(path));
        var cut = log.Length > _maxLogBytes;
        if (cut)
            log.Seek(-_maxLogBytes, SeekOrigin.End);
        using var reader = new StreamReader(log, Encoding.UTF8);
        if (cut)
        {
            reader.ReadLine(); // the rest of a line cut in two
            entry.WriteLine("(the beginning of this log was left out)");
        }
        while (reader.ReadLine() is { } line)
            entry.WriteLine(_filter.Clean(line));
    }

    private StreamWriter Entry(ZipArchive zip, string name) => new(zip.CreateEntry(name).Open(), _utf8);
}
