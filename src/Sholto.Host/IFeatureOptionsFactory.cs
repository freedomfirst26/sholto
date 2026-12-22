using Sholto.Interface.MainUI.Configuration;

namespace Sholto.Host;

public interface IFeatureOptionsFactory
{
    FeatureOptions Create(string settingsJson);
}
