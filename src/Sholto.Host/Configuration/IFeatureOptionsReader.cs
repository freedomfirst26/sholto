using Sholto.Interface.MainUI.Configuration;

namespace Sholto.Host.Configuration;

public interface IFeatureOptionsReader
{
    FeatureOptions Read();
}
