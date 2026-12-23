using Xunit;

namespace Sholto.App.Audio.Tests.GainStaging;

/// <summary>Runs alone, never beside another test. SoundFlow's nested <c>Process</c> calls rent two buffers of one size from the
/// process-wide array pool, and the second sits where any thread can take it. A test running at the same time that does makes
/// SoundFlow allocate a new one, which an allocation test then counts.</summary>
[CollectionDefinition(Name, DisableParallelization = true)]
public sealed class SharedArrayPoolCollection
{
    public const string Name = "Shared array pool";
}
