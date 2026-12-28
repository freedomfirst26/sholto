using Sholto.App.Audio.Decks;
using Sholto.App.Audio.Output;
using Sholto.App.Audio.Recording;
using Sholto.Interface.Bench.Rendering;
using SoundFlow.Structs;
using SfEngine = SoundFlow.Abstracts.AudioEngine;

namespace Sholto.Interface.Bench.Engines;

/// <summary>The C# engine: SoundFlow decks on one engine object, mixed by the app's <c>CueOutputRouter</c>.</summary>
/// <param name="engine">The SoundFlow engine every deck of this one attaches to.</param>
/// <param name="deckFactory">Builds each deck and supplies the format it is attached with.</param>
public sealed class ManagedBenchEngine(SfEngine engine, IBenchDeckFactory deckFactory) : IBenchEngine
{
    private readonly SfEngine _engine = engine;
    private readonly IBenchDeckFactory _deckFactory = deckFactory;

    public Deck CreateDeck() => _deckFactory.CreateDeck();

    public void Attach(Deck deck) => deck.AttachEngine(_engine, _deckFactory.DeckFormat);

    public IBenchOutput CreateOutput(AudioFormat deviceFormat, IReadOnlyList<Deck> decks, ICueOutputRouterFactory routers) =>
        new ManagedBenchOutput(routers.Create(_engine, deviceFormat, [.. decks.Select(d => d.EngineDeck())],
            masterCueActive: false, new NullMasterTap(), headphoneMix: null));

    /// <summary>Nothing: an engine that never opened a device is left to the collector.</summary>
    public void Dispose()
    {
    }
}
