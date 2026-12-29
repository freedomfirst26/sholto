namespace Sholto.Architecture.Tests;

/// <summary>An options class for <see cref="OptionsDefaultsTests"/> to look at.</summary>
public sealed class PlantedOptions
{
    public string Name { get; init; } = "deck";
    public TimeSpan Hold { get; init; } = TimeSpan.FromSeconds(1.5);
    public double[] Beats { get; init; } = [0.5, 4];
}
