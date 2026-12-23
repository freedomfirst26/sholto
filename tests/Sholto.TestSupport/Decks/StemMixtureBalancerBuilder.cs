using Microsoft.Extensions.Options;
using Sholto.App.Audio.Stems;
using Sholto.Data.Logging;

namespace Sholto.TestSupport.Decks;

/// <summary>The balancer as the app wires it, at default options.</summary>
internal sealed class StemMixtureBalancerBuilder
{
    public StemMixtureBalancer Build(ILog? log = null)
    {
        var options = Options.Create(new StemBalanceOptions());
        return new StemMixtureBalancer(new StemAgreementMeter(options), options, log ?? new RecordingLog("Stems"));
    }
}
