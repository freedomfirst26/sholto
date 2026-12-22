using Sholto.Interface.MainUI;

namespace Sholto.Host;

public interface IFeatureOptionsFactory
{
    FeatureOptions Create(string settingsJson);
}
