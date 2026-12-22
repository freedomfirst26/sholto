using Sholto.App.ExternalTools.Discovery;

namespace Sholto.Host.Stacks;

/// <summary>Builds the <see cref="IExternalToolFinder"/> over the per-run tool options,
/// which only <see cref="ExternalToolStackFactory.Build"/> has.</summary>
public interface IExternalToolFinderFactory
{
    IExternalToolFinder Create(ExternalToolOptions options);
}
