using Sholto.Data;

namespace Sholto.App.Tests;

/// <summary>Takes <see cref="SetMixRecordingFolder"/> and does nothing: stands in for the host's recording folder.</summary>
internal sealed class IgnoredMixRecordingFolder : ICommandHandler<SetMixRecordingFolder>
{
    public void Handle(in SetMixRecordingFolder command)
    {
    }
}
