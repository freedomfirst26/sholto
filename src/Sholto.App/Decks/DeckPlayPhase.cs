using Sholto.Data.Decks;
using Sholto.Data.Messaging;
using Sholto.Data.Timing;

namespace Sholto.App.Decks;

/// <summary>See <see cref="IDeckPlayPhase"/>.</summary>
public sealed class DeckPlayPhase(int index, IFrameClock clock, IEventPublisher publisher) : IDeckPlayPhase
{
    /// <summary>Half of the end-of-track flash period: 400 ms lit, 400 ms dark (800 ms period, the old
    /// disc-ring rhythm).</summary>
    private const double FlashHalfPeriodMs = 400;

    private const double NearEndPosition = 0.9;

    private readonly int _index = index;
    private readonly IFrameClock _clock = clock;
    private readonly IEventPublisher _publisher = publisher;

    private bool _isPlaying;
    private double _playPosition;
    private PlayPhase _lastPlayState = PlayPhase.Stopped;
    private bool _flashOn;
    private DateTime _endingSince;
    private bool _waiting;
    private bool _waitFlashOn;
    private DateTime _waitingSince;

    public event Action<DeckChange>? Changed;

    public bool IsPlaying
    {
        get => _isPlaying;
        set
        {
            if (_isPlaying == value) return;
            _isPlaying = value;
            Changed?.Invoke(DeckChange.IsPlaying);
            RefreshPlayState();
        }
    }

    public PlayPhase PlayState =>
        !_isPlaying ? PlayPhase.Stopped :
        IsNearEnd   ? PlayPhase.Ending :
                      PlayPhase.Playing;

    private bool IsNearEnd => _playPosition >= NearEndPosition;

    public bool EndFlashOn => _lastPlayState == PlayPhase.Ending && _flashOn;

    public double PlayPosition
    {
        get => _playPosition;
        set
        {
            _playPosition = value;
            Changed?.Invoke(DeckChange.PlayPosition);
            // Position can cross the near-end threshold without any play/pause event, so re-derive the
            // transport state here too (Playing -> Ending).
            RefreshPlayState();
        }
    }

    public bool Waiting
    {
        get => _waiting;
        set
        {
            if (_waiting == value) return;
            _waiting = value;
            _waitingSince = _clock.Now;
            _waitFlashOn = value;
            PublishWaiting();
        }
    }

    /// <summary>Recompute the play phase after a trigger (play/pause OR position crossing the near-end
    /// threshold). On a change: stamp the moment Ending began (the flash phase counts from it), and tell the
    /// view model and the bus.</summary>
    private void RefreshPlayState()
    {
        var state = PlayState;
        if (state == _lastPlayState) return;
        _lastPlayState = state;

        if (state == PlayPhase.Ending)
        {
            _endingSince = _clock.Now;
            _flashOn = true;
        }
        else
        {
            _flashOn = false;
        }

        Changed?.Invoke(DeckChange.PlayState);
        PublishPhase();
    }

    /// <summary>The single end-of-track flash: lit for the first <see cref="FlashHalfPeriodMs"/> after
    /// Ending began, then alternating. The phase is a pure function of the frame clock, so the controller
    /// light and the disc ring (both fed from here) cannot drift apart. A deck waiting for its track blinks the same way.
    /// Allocation-free.</summary>
    public void UpdateFlash()
    {
        if (_waiting && IsLit(_waitingSince) != _waitFlashOn)
        {
            _waitFlashOn = !_waitFlashOn;
            PublishWaiting();
        }
        if (_lastPlayState != PlayPhase.Ending || IsLit(_endingSince) == _flashOn) return;
        _flashOn = !_flashOn;
        Changed?.Invoke(DeckChange.EndFlash);
        PublishPhase();
    }

    /// <summary>Whether a blink that began at <paramref name="since"/> is in a lit half now.</summary>
    private bool IsLit(DateTime since) =>
        ((long)(Math.Max(0, (_clock.Now - since).TotalMilliseconds) / FlashHalfPeriodMs) & 1L) == 0;

    public void PublishCurrent()
    {
        PublishPhase();
        PublishWaiting();
    }

    private void PublishPhase() =>
        _publisher.Publish(new DeckPlayStateChanged(_index, _lastPlayState, EndFlashOn));

    private void PublishWaiting() =>
        _publisher.Publish(new DeckPlayWaitingChanged(_index, _waiting, _waitFlashOn));
}
