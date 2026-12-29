using Sholto.Host.Crash;

namespace Sholto.Host.Stacks;

/// <summary>What <c>Main</c> knows before the app is built: the app version, the window's renderers in the order they are
/// tried, and how the last run ended.</summary>
public sealed record StartFacts(string Version, string Renderers, LastRun LastRun);
