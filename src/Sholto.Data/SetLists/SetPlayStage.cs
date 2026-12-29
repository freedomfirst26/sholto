namespace Sholto.Data.SetLists;

/// <summary>Where a followed set stands. <see cref="LoadNext"/>: the next song waits for the DJ to load it. <see cref="Loading"/>: a
/// song of the set is loading. <see cref="Planned"/>: both songs are ready and the join is ahead; the DJ queues it.
/// <see cref="Armed"/> and <see cref="Running"/>: the DJ queued the next song, and the phrase transition is before its IN marker or
/// past it. <see cref="ByHand"/>: there is no planned join to queue, see the reason. <see cref="Finished"/>: the last song.</summary>
public enum SetPlayStage { Off, LoadNext, Loading, Planned, Armed, Running, ByHand, Finished }
