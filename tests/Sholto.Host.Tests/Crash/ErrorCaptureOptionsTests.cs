using Sholto.Host.Crash;

namespace Sholto.Host.Tests.Crash;

public sealed class ErrorCaptureOptionsTests
{
    [Fact]
    public void The_defaults()
    {
        var options = new ErrorCaptureOptions();

        Assert.Equal(100, options.LogLines);
        Assert.Equal(20, options.LinesBefore);
        Assert.Equal(400, options.LinesAfter);
        Assert.Equal(1, options.MirrorCheckSeconds);
    }
}
