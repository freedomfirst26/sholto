using Sholto.App.Audio.Playback;

namespace Sholto.App.Audio.Tests;

/// <summary>Wraps each deck it is asked for in a <see cref="SpyDeckPlayback"/> and remembers the last.</summary>
internal sealed class SpyDeckPlaybackFactory(IDeckPlaybackFactory inner) : IDeckPlaybackFactory
{
    private readonly IDeckPlaybackFactory _inner = inner;

    public SpyDeckPlayback? Last { get; private set; }

    public IDeckPlayback Create(int deckIndex) => Last = new SpyDeckPlayback(_inner.Create(deckIndex));
}
