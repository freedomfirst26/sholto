# Oddities of the C# sound engine

Found while making the Rust engine match it. The Rust engine does the same, on purpose; each is for the maintainer to
decide, and a fix goes into both engines together.

1. **A seek's fade steps when a buffer ends inside it.** The fade runs over 256 frames from the last frame played. When
   the sound card's buffer is shorter than that, the next buffer goes on with the same ramp but starts from the last
   *faded* frame, so the sound jumps a little. With Sholto's 20 ms period (960 frames) it never happens. It would with a
   period under 5.4 ms, so fix it before lowering the delay that far. `StemFadeIn.Apply`, `ScratchDataProvider.ApplyFadeIn`.
2. **An odd loop end stops the deck at loop-out.** The app only sends even positions.

3. **With an effect mix other than 1, the trans gate's timing inside a buffer is slightly off.** It works out each
   256-frame piece from the same playhead.
