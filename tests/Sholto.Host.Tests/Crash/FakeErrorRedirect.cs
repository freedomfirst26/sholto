using Sholto.Host.Crash;

namespace Sholto.Host.Tests.Crash;

/// <summary>Records where the error output would go. The real one would take the test runner's own.</summary>
internal sealed class FakeErrorRedirect(string? target, bool works = true) : IStandardErrorRedirect
{
    private readonly string? _target = target;
    private readonly bool _works = works;

    public string? Path { get; private set; }

    public string? CurrentTarget() => _target;

    public bool AppendTo(string path)
    {
        Path = path;
        return _works;
    }
}
