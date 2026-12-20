using Sholto.App.Analysis.Stems;

namespace Sholto.Interface.Bench.LoadStall;

/// <summary>The files the load-stall scenario plays and loads.</summary>
/// <param name="PlayingTrack">What deck 1 plays throughout.</param>
/// <param name="LoadedTrack">What deck 2 loads, each time.</param>
/// <param name="Stems">The four stems deck 2 switches to after each load.</param>
public sealed record LoadStallFixture(string PlayingTrack, string LoadedTrack, StemPaths Stems);
