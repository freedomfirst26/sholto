using Sholto.Interface.MainUI;

namespace Sholto.Host.Configuration;

public interface IFeatureOptionsFactory
{
    FeatureOptions Create(string settingsJson);
}
