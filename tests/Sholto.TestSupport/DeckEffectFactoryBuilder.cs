using Microsoft.Extensions.Options;
using Sholto.App.Audio;
using Sholto.App.Audio.BeatFx;

namespace Sholto.TestSupport;

internal sealed class DeckEffectFactoryBuilder
{
    public DeckEffectFactory Build(EffectDriveOptions? drive = null) =>
        new(new TempoMath(), Options.Create(new TrimOptions()), Options.Create(drive ?? new EffectDriveOptions()),
            new BeatFxCatalog(), Options.Create(new BeatFxRackOptions()));
}
