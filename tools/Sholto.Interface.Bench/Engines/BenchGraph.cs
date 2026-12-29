using Sholto.Interface.Bench.Behaviour;
using Sholto.Interface.Bench.Headless;
using Sholto.Interface.Bench.LoadStall;
using Sholto.Interface.Bench.Rendering;

namespace Sholto.Interface.Bench.Engines;

/// <summary>What the commands that play sound run on, composed over one engine.</summary>
public sealed record BenchGraph(
    IBenchDeck BenchDeck,
    IOfflineRenderer Renderer,
    IDeckAdvance DeckAdvance,
    IHeadlessHost HeadlessHost,
    IInputLatencyBenchmark Latency,
    ILoadStallCommand LoadStall);
