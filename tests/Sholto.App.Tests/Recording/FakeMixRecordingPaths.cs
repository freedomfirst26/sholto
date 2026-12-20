using Sholto.App.Audio.Recording;

namespace Sholto.App.Tests.Recording;

/// <summary>Hands out <c>take-1.wav</c>, <c>take-2.wav</c>, …, or throws <see cref="Failure"/> when it is set, or
/// <see cref="FolderFailure"/> for <see cref="FailingFolder"/> only. Remembers every folder it was asked for.</summary>
internal sealed class FakeMixRecordingPaths : IMixRecordingPaths
{
    private int _taken;

    public string DefaultFolder => "/default";

    public Exception? Failure { get; set; }

    public string? FailingFolder { get; set; }

    public Exception FolderFailure { get; set; } = new UnauthorizedAccessException("Access denied");

    public DateTime? LastLocalNow { get; private set; }

    public List<string> Folders { get; } = [];

    public string Next(string folder, DateTime localNow)
    {
        Folders.Add(folder);
        if (Failure is { } failure) throw failure;
        if (folder == FailingFolder) throw FolderFailure;
        LastLocalNow = localNow;
        return $"take-{++_taken}.wav";
    }
}
