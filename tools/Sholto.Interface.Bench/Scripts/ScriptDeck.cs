using Sholto.App.Audio.Playback;

namespace Sholto.Interface.Bench.Scripts;

/// <summary>What the player keeps for one deck: the playback, and what the deck's control code would keep and put on each new
/// track or stem mix.</summary>
internal sealed class ScriptDeck(IDeckPlayback playback)
{
    public IDeckPlayback Playback { get; } = playback;

    public float Speed { get; set; } = 1f;

    public bool KeyLock { get; set; }

    public float[] StemGains { get; } = [1f, 1f, 1f, 1f];

    /// <summary>Tracks that have run out so far.</summary>
    public int EndsOfTrack { get; set; }

    /// <summary>Whether it was playing as the block being rendered began.</summary>
    public bool WasPlaying { get; set; }

    public void ResetStemGains() => Array.Fill(StemGains, 1f);
}
