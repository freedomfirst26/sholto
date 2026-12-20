using SfEngine = SoundFlow.Abstracts.AudioEngine;

namespace Sholto.Interface.Bench.Headless;

/// <summary>A headless graph opened for a render the caller drives itself: the session (decks, gesture host on a
/// render-time clock) and the offline engine its decks are attached to, for the caller's own output router.</summary>
public sealed record HeadlessRender(HeadlessSession Session, SfEngine Engine);
