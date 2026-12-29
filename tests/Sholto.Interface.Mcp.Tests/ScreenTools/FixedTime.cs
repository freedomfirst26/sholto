namespace Sholto.Interface.Mcp.Tests.ScreenTools;

/// <summary>A clock that stands where the test puts it.</summary>
public sealed class FixedTime : TimeProvider
{
    public DateTimeOffset Now { get; set; } = new(2026, 1, 2, 3, 4, 5, TimeSpan.Zero);

    public override DateTimeOffset GetUtcNow() => Now;
}
