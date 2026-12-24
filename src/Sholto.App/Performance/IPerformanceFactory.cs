using Microsoft.Extensions.Options;
using Sholto.Data.Timing;
using Sholto.App.Decks;
using Sholto.App.Decks.Loops;
using Sholto.App.Decks.MemoryCues;
using Sholto.App.Dsp;
using Sholto.App.Transitions;
using Sholto.App.VocalClash;

namespace Sholto.App.Performance;

/// <summary>Builds the <see cref="PerformanceStack"/>.</summary>
public interface IPerformanceFactory
{
    PerformanceStack Build(IDecks decks, IPlaybackRequests playback,
        IOptions<ScratchOptions> scratchOptions, IOptions<MagnetismOptions> magnetismOptions, IOptions<VocalClashOptions> vocalClashOptions,
        IOptions<TransitionOptions> transitionOptions, IFrameClock clock,
        IManualLoopControl manualLoop, IDeckMemory memory, IMagnalockSwitch magnalock, ICrossfadeCurve crossfade);
}
