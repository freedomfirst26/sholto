using Microsoft.Extensions.Options;
using Sholto.Interface.Mcp.Snapshot;

namespace Sholto.Interface.Mcp.CueTools;

/// <summary>See <see cref="IPlayheadLanding"/>.</summary>
public sealed class PlayheadLanding(IAppSnapshot snapshot, IOptions<McpOptions> options) : IPlayheadLanding
{
    private readonly IAppSnapshot _snapshot = snapshot;
    private readonly McpOptions _options = options.Value;

    // A playing deck has already moved on past the target by the time it is looked at, by at most the wait itself.
    public bool HasLanded(int deck, double target)
    {
        var state = _snapshot.Deck(deck);
        var past = state.Frame.PlaybackSeconds - target;
        var playedOn = state.IsPlaying ? _options.SeekWaitSeconds * Math.Max(1, state.Frame.PlaybackSpeed) : 0;
        return past >= -_options.SeekToleranceSeconds && past <= _options.SeekToleranceSeconds + playedOn;
    }

    public bool HasLandedInLoop(int deck, double start, double end)
    {
        var at = _snapshot.Deck(deck).Frame.PlaybackSeconds;
        return HasLanded(deck, start)
            || (at >= start - _options.SeekToleranceSeconds && at <= end + _options.SeekToleranceSeconds);
    }
}
