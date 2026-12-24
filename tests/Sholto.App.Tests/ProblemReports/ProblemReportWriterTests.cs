using System.IO.Compression;
using Microsoft.Extensions.Options;
using Sholto.App.ProblemReports;

namespace Sholto.App.Tests.ProblemReports;

/// <summary>The zip holds the newest logs and the summary, with personal details taken out, and nothing else from the data
/// folder.</summary>
public sealed class ProblemReportWriterTests : IDisposable
{
    private const int Megabyte = 1024 * 1024;

    private readonly string _root = Directory.CreateTempSubdirectory("sholto-report").FullName;
    private readonly string _logs;
    private readonly string _out;

    public ProblemReportWriterTests()
    {
        _logs = Directory.CreateDirectory(Path.Combine(_root, "logs")).FullName;
        _out = Directory.CreateDirectory(Path.Combine(_root, "out")).FullName;
    }

    public void Dispose() => Directory.Delete(_root, recursive: true);

    private void Log(string name, string text) => File.WriteAllText(Path.Combine(_logs, name), text);

    private string Write(params string[] folders) => new ProblemReportWriter(
        new ProblemReportFiles(_logs, [new LogFileKind("sholto-*.log", 2), new LogFileKind("crash-*.log", 10)]),
        new FixedSystemSummary("Processor: fast", "data in /home/demo/x"),
        new PersonalDetailsFilter("/home/demo", "demo"),
        new FixedReportFolders(folders.Length == 0 ? [_out] : folders),
        TimeProvider.System,
        Options.Create(new ProblemReportOptions { MaxLogMegabytes = 1 })).Write();

    private Dictionary<string, string> Read(string path)
    {
        using var zip = ZipFile.OpenRead(path);
        return zip.Entries.ToDictionary(entry => entry.FullName, entry =>
        {
            using var reader = new StreamReader(entry.Open());
            return reader.ReadToEnd();
        });
    }

    [Fact]
    public void It_holds_the_newest_logs_and_the_summary_and_nothing_else()
    {
        Log("sholto-2026-12-22.log", "old");
        Log("sholto-2026-12-23.log", "loaded /home/demo/Music/Song.mp3\n");
        Log("sholto-2026-12-24.log", "today\n");
        Log("crash-2026-12-23.log", "Fatal error. /media/demo/Data\n");
        Log("library.db", "never");
        Log("song.mp3", "never");

        var path = Write();

        Assert.Equal(_out, Path.GetDirectoryName(path));
        Assert.Matches(@"^sholto-problem-report-\d{4}-\d\d-\d\d-\d{6}\.zip$", Path.GetFileName(path));
        var entries = Read(path);
        Assert.Equal(["logs/crash-2026-12-23.log", "logs/sholto-2026-12-23.log", "logs/sholto-2026-12-24.log", "summary.txt"],
            entries.Keys.Order(StringComparer.Ordinal));
        Assert.Contains("loaded <home>/Music/Song.mp3", entries["logs/sholto-2026-12-23.log"]);
        Assert.Contains("/media/<user>/Data", entries["logs/crash-2026-12-23.log"]);
        Assert.Contains("Processor: fast", entries["summary.txt"]);
        Assert.DoesNotContain(entries.Values, text => text.Contains("demo", StringComparison.OrdinalIgnoreCase));
        Assert.Equal([path], Directory.GetFiles(_out));
    }

    [Fact]
    public void A_log_that_is_open_and_being_written_to_is_included()
    {
        using var open = new StreamWriter(new FileStream(Path.Combine(_logs, "sholto-2026-12-24.log"), FileMode.Append, FileAccess.Write,
            FileShare.ReadWrite | FileShare.Delete));
        open.WriteLine("still going");
        open.Flush();

        Assert.Contains("still going", Read(Write())["logs/sholto-2026-12-24.log"]);
    }

    [Fact]
    public void A_very_long_log_loses_its_beginning()
    {
        Log("sholto-2026-12-24.log", "the first line\n" + string.Concat(Enumerable.Repeat(new string('x', 1023) + "\n", 2 * Megabyte / 1024)) + "the last line\n");

        var text = Read(Write())["logs/sholto-2026-12-24.log"];

        Assert.StartsWith("(the beginning of this log was left out)", text);
        Assert.EndsWith("the last line\n", text.ReplaceLineEndings("\n"));
        Assert.InRange(text.Length, 1, Megabyte + 100);
    }

    [Fact]
    public void Without_any_log_there_is_still_a_summary()
    {
        Directory.Delete(_logs);

        Assert.Equal(["summary.txt"], Read(Write()).Keys);
    }

    [Fact]
    public void A_folder_that_cannot_take_it_is_passed_over() =>
        Assert.Equal(_out, Path.GetDirectoryName(Write(Path.Combine(_root, "unplugged"), _out)));

    [Fact]
    public void When_no_folder_can_take_it_the_writer_says_why() =>
        Assert.Throws<IOException>(() => Write(Path.Combine(_root, "unplugged")));
}
