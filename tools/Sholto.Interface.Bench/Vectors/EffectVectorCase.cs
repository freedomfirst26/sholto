namespace Sholto.Interface.Bench.Vectors;

/// <summary>A named script to run against a fresh effect; <paramref name="Clock"/> attaches a position clock (trans).</summary>
internal sealed record EffectVectorCase(string Name, Action<EffectRun> Script, bool Clock = false);
