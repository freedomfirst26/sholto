using Microsoft.Extensions.Options;

namespace Sholto.App.Planted;

public sealed class PlantedTags
{
    private readonly IOptions<PlantedOptions> _options;
    public PlantedTags(IOptions<PlantedOptions> options) { _options = options; }
    public int Limit() => _options.Value.Limit;
}
