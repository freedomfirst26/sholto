using Sholto.App.ExternalTools.Discovery;

namespace Sholto.Host;

/// <summary>Builds the real <see cref="ExternalToolFinder"/>.</summary>
public sealed class ExternalToolFinderFactory : IExternalToolFinderFactory
{
    public IExternalToolFinder Create(ExternalToolOptions options) => new ExternalToolFinder(options);
}
