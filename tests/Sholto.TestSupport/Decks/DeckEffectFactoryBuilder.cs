using Microsoft.Extensions.Options;
using Sholto.App.Audio.BeatFx;
using Sholto.App.Audio.Effects;
using Sholto.App.Audio.Tempo;

namespace Sholto.TestSupport.Decks;

internal sealed class DeckEffectFactoryBuilder
{
    public DeckEffectFactory Build(EffectDriveOptions? drive = null) =>
        new(new TempoMath(), Options.Create(new TrimOptions()), Options.Create(drive ?? new EffectDriveOptions()),
            new BeatFxCatalog(), Options.Create(new BeatFxRackOptions()));
}
