using Sholto.App.Audio.Stems;


namespace Sholto.TestSupport.Decks;

/// <summary>A stem control that records what it is asked to push to the audio, in order.</summary>
internal sealed class SpyStemControl : IStemControl
{
    public List<(int Group, bool Active)> Mutes { get; } = [];

    public List<(int Group, double Level)> Levels { get; } = [];

    /// <summary>The last cap a transition put on each group (0 drums, 1 vocals, 2 instrumental); 1 = none.</summary>
    public double[] Caps { get; } = [1, 1, 1];

    public void SetStemGroup(int group, bool active) => Mutes.Add((group, active));

    public void SetStemGroupLevel(int group, double level) => Levels.Add((group, level));

    public void SetStemGroupCap(int group, double cap) => Caps[group] = cap;
}
