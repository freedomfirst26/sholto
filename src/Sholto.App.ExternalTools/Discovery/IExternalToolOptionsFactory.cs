namespace Sholto.App.ExternalTools.Discovery;

/// <summary>Builds the external-tool options.</summary>
public interface IExternalToolOptionsFactory
{
    ExternalToolOptions FromEnvironment();
    ExternalToolOptions Linux();
}
