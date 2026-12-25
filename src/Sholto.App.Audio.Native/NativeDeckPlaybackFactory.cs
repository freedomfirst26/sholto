using Sholto.App.Audio.Effects;
using Sholto.App.Audio.Playback;
using Sholto.Data.Logging;

namespace Sholto.App.Audio.Native;

/// <summary>Builds each deck of the native engine; they all share its session.</summary>
internal sealed class NativeDeckPlaybackFactory(
    NativeEngineSession session,
    IDeckEffectCatalog catalog,
    ILog log) : INativeDeckPlaybackFactory
{
    private readonly NativeEngineSession _session = session;
    private readonly IDeckEffectCatalog _catalog = catalog;
    private readonly ILog _log = log;
    private readonly List<NativeDeckPlayback> _built = [];

    /// <summary>The decks built so far, for the event pump.</summary>
    public IReadOnlyList<NativeDeckPlayback> Built => _built;

    public IDeckPlayback Create(int deckIndex)
    {
        var deck = new NativeDeckPlayback(_session, deckIndex, _catalog, new SoundFlowSeekRounding(), _log);
        _session.Join(deck);
        _built.Add(deck);
        return deck;
    }
}
