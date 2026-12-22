using Sholto.Interface.MainUI.Configuration;

namespace Sholto.Host.Configuration;

public interface IFeatureOptionsFactory
{
    FeatureOptions Create(string settingsJson);
}
