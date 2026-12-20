using Sholto.App.Recording;

namespace Sholto.App.Tests.Recording;

/// <summary>A recording folder set by the test: <see cref="Chosen"/> null means the default.</summary>
internal sealed class FakeMixRecordingFolder(string defaultFolder) : IMixRecordingFolder
{
    private readonly string _default = defaultFolder;

    public string? Chosen { get; set; }

    public string Current => Chosen ?? _default;

    public string Default => _default;

    public bool IsDefault => Chosen is null;

    public void Start()
    {
    }
}
