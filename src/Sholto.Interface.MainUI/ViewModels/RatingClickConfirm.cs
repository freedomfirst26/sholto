using Microsoft.Extensions.Options;
using Sholto.Data.Library;
using Sholto.Data.Messaging;
using Sholto.Data.Timing;
using Sholto.Interface.MainUI.Configuration;

namespace Sholto.Interface.MainUI.ViewModels;

/// <summary>
/// Keeps an accidental click from changing a song's star rating. A click on an unrated song rates it at once. On a
/// rated song a click only arms the change: the row previews the proposed rating (<see cref="TrackRow.PendingRating"/>)
/// and nothing is sent; a second click on the same star within the window commits it, through the same
/// <see cref="SetTrackRating"/> the single click used to send. A click on another star re-arms at that star; the
/// window running out, or <see cref="Cancel"/> (a click elsewhere, Esc, a scroll), shows the saved rating again.
/// Clicking the star that is the current rating arms a clear, committed the same way.
/// </summary>
public sealed class RatingClickConfirm : IRatingClickConfirm, IFrameTickHandler
{
    /// <summary>After the view models that tick at 100: this only watches the time.</summary>
    public const int ClockOrder = 110;

    private readonly ICommandSender _sender;
    private readonly IFrameClock _clock;
    private readonly TimeSpan _window;
    private TrackRow? _row;
    private int _star;
    private DateTime _armedAt;

    public RatingClickConfirm(ICommandSender sender, IFrameClock clock, IOptions<RatingClickOptions> options)
    {
        _sender = sender;
        _clock = clock;
        _window = TimeSpan.FromMilliseconds(options.Value.ConfirmWindowMs);
        clock.Subscribe(this, ClockOrder);
    }

    public bool IsPending => _row is not null;

    public void Click(TrackRow row, int clicked, Origin origin)
    {
        if (clicked < 1 || clicked > StarRatingExtensions.MaxStars) return;
        var current = row.Rating;
        if (current == 0)
        {
            Cancel();
            _sender.Send(new SetTrackRating(row.FilePath, clicked, origin));
            return;
        }
        if (_row is { } armed && armed.FilePath == row.FilePath && _star == clicked && _clock.Now - _armedAt <= _window)
        {
            Cancel();
            _sender.Send(new SetTrackRating(row.FilePath, current.AfterClick(clicked), origin));
            return;
        }
        Cancel();
        _row = row;
        _star = clicked;
        _armedAt = _clock.Now;
        row.PendingRating = current.AfterClick(clicked);
    }

    public void Cancel()
    {
        if (_row is null) return;
        _row.PendingRating = null;
        _row = null;
        _star = 0;
    }

    public void OnFrame(DateTime now)
    {
        if (_row is not null && now - _armedAt > _window) Cancel();
    }
}
