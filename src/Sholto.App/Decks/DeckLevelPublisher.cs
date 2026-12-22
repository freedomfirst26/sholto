using Sholto.Data.Decks;
using Sholto.Data.Messaging;
using Sholto.Data.Timing;

namespace Sholto.App.Decks;

/// <summary>Turns each deck's post-fader peak (taken from the audio path's lock-free tap) into <see cref="DeckLevelChanged"/>
/// events at about 30 Hz, from the frame tick on the app thread. A meter rises at once and falls at a steady rate, and an
/// event goes out only when the level has changed, so a silent deck publishes nothing.</summary>
public sealed class DeckLevelPublisher(IDecks decks, IFrameClock clock, IEventPublisher publisher, DeckLevelOptions options) : IFrameTickHandler
{
    private const int Order = 50;

    private readonly IDecks _decks = decks;
    private readonly IFrameClock _clock = clock;
    private readonly IEventPublisher _publisher = publisher;
    private readonly TimeSpan _interval = TimeSpan.FromSeconds(1.0 / options.RateHz);
    private readonly double _fallDbPerSecond = options.FallDbPerSecond;
    private readonly double _changeEpsilon = options.ChangeEpsilon;
    private readonly double[] _held = new double[IDecks.Count];
    private readonly double[] _published = new double[IDecks.Count];
    private DateTime _last;

    public void Start() => _clock.Subscribe(this, Order);

    public void OnFrame(DateTime now)
    {
        if (_last != default && now - _last < _interval) return;
        double dt = _last == default ? _interval.TotalSeconds : (now - _last).TotalSeconds;
        _last = now;
        double fall = Math.Pow(10.0, -_fallDbPerSecond * dt / 20.0);
        for (int deck = 0; deck < IDecks.Count; deck++)
        {
            double peak = _decks.DeckFor(deck).Mixer.TakePostFaderPeak();
            double level = Math.Max(peak, _held[deck] * fall);
            if (level < _changeEpsilon) level = 0;
            _held[deck] = level;
            if (Math.Abs(level - _published[deck]) < _changeEpsilon && (level != 0 || _published[deck] == 0)) continue;
            _published[deck] = level;
            _publisher.Publish(new DeckLevelChanged(deck, level));
        }
    }
}
