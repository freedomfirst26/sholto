using Sholto.Data.Health;
using Sholto.Data.Messaging;

namespace Sholto.App.Tests;

/// <summary>Takes <see cref="SetRustSoundEngine"/> and does nothing: stands in for the host's sound engine switch.</summary>
internal sealed class IgnoredSoundEngine : ICommandHandler<SetRustSoundEngine>
{
    public void Handle(in SetRustSoundEngine command)
    {
    }
}
